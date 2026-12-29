// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Decides what an environment does with a request that arrived on the tunnel. The tunnel is typed operations only: a request is run when the operation
/// is known, the control room resource allows it, the grant is signed by the control plane for exactly this request, and what it acts on is in a namespace
/// the control room may act in. Anything else is answered with a stable error and changes nothing.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="store">The <see cref="ControlRoomGrantStore"/>.</param>
/// <param name="registry">The <see cref="ControlRoomGrantRegistry"/>.</param>
/// <param name="planner">The <see cref="ControlRoomCapabilityPlanner"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomDispatcher(
    IControlRoomCluster cluster,
    ControlRoomGrantStore store,
    ControlRoomGrantRegistry registry,
    ControlRoomCapabilityPlanner planner,
    TimeProvider timeProvider,
    ILogger<ControlRoomDispatcher> logger)
{
    const int DefaultConcurrentRequests = 8;

    const int MaximumRemembered = 10_000;
    static readonly TimeSpan _interruptedAuditTimeout = TimeSpan.FromSeconds(5);
    static readonly string[] _management = [ControlRoomOperations.Describe, ControlRoomOperations.PutGrant, ControlRoomOperations.GrantsList, ControlRoomOperations.RevokeGrant];
    readonly ConcurrentDictionary<string, DateTimeOffset> _seen = new(StringComparer.Ordinal);

    /// <summary>
    /// Handles one request.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/> that holds the tunnel.</param>
    /// <param name="request">The request frame.</param>
    /// <param name="controlPlane">The certificate the control plane's tunnel presented, which the grant must be signed with.</param>
    /// <param name="version">The version of the operator, reported by <see cref="ControlRoomOperations.Status"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The frame that answers the request.</returns>
    public Task<TunnelFrame> Handle(ControlRoom controlRoom, TunnelFrame request, X509Certificate2 controlPlane, string version, CancellationToken cancellationToken) =>
        Handle(controlRoom, request, controlPlane, version, null, cancellationToken);

    /// <summary>
    /// Runs a request, or refuses it, for the environment that holds a given identity.
    /// </summary>
    /// <param name="controlRoom">The control room the request arrived for.</param>
    /// <param name="request">The request frame.</param>
    /// <param name="controlPlane">The certificate the control plane presented on the tunnel, which grants are signed with.</param>
    /// <param name="version">The version of the operator.</param>
    /// <param name="identity">The identity in this environment's certificate, which a grant that names an audience must name; null leaves it unchecked.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The frame to answer with.</returns>
    public async Task<TunnelFrame> Handle(ControlRoom controlRoom, TunnelFrame request, X509Certificate2 controlPlane, string version, string? identity, CancellationToken cancellationToken)
    {
        var operation = request.Operation;
        if (!ControlRoomOperations.All.Contains(operation, StringComparer.Ordinal))
        {
            return Refuse(controlRoom, request, ControlRoomErrors.UnknownOperation, string.Empty);
        }

        var plan = Plan(controlRoom, request, controlPlane, identity, version);
        if (plan is null)
        {
            return Refuse(controlRoom, request, ControlRoomErrors.InvalidRequest, string.Empty);
        }

        var now = timeProvider.GetUtcNow();
        var proof = ControlRoomGrants.Verify(request.Grant, controlPlane, request.RequestId, operation, plan.Target, now, identity, request.Payload ?? []);
        if (proof is null)
        {
            return Refuse(controlRoom, request, ControlRoomErrors.NoGrant, string.Empty);
        }

        var who = new Caller(proof.Subject, proof.Actor ?? string.Empty, proof.Session ?? string.Empty);
        var namespaces = ControlRoomNames.Namespaces(controlRoom);
        return string.IsNullOrEmpty(proof.GrantId)
            ? await HandleStandalone(controlRoom, request, plan, proof, who, namespaces, cancellationToken)
            : await HandleUnderGrant(controlRoom, request, plan, proof, who, namespaces, cancellationToken);
    }

    /// <summary>
    /// Gets the short opaque id the log carries instead of a subject, which may identify a person. The same subject is always the same id.
    /// </summary>
    /// <param name="subject">The subject.</param>
    /// <returns>The id.</returns>
    internal static string AuditId(string subject) =>
        subject.Length == 0 ? "unknown" : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(subject)))[..12];

    /// <summary>
    /// Gets whether a value can be the name of a namespace or a resource.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    // A name goes into the path of a call to the cluster, so only what the cluster itself accepts as a name is taken: nothing with a slash or a dot-dot in it.
    static bool IsName(string? value) => ControlRoomSpecValidator.IsName(value);

    static bool IsNamespace(string? value) => ControlRoomSpecValidator.IsLabel(value);

    static TunnelFrame Answer<T>(TunnelFrame request, T value) => new()
    {
        Kind = TunnelFrameKind.Response,
        RequestId = request.RequestId,
        Operation = request.Operation,
        Payload = ControlRoomJson.Write(value),
        Final = true
    };

    static bool IsManagement(string operation) => _management.Contains(operation, StringComparer.Ordinal);

    async Task<TunnelFrame> HandleStandalone(ControlRoom controlRoom, TunnelFrame request, PlannedOperation plan, ControlRoomGrant proof, Caller who, IReadOnlyList<string> namespaces, CancellationToken cancellationToken)
    {
        // A request that names no stored grant is the control plane acting for itself: the operations it manages the environment with, and the ones the resource still allows by name.
        var operation = request.Operation;
        if (!IsManagement(operation) && !(ControlRoomOperations.Original.Contains(operation, StringComparer.Ordinal) && controlRoom.Spec.AllowedOperations.Contains(operation, StringComparer.Ordinal)))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.NotAllowed, who);
        }

        // A grant is good for one delivery of its request: a request id that was already run is refused, until the grant itself has expired and could not be used anyway.
        var now = timeProvider.GetUtcNow();
        foreach (var expired in _seen.Where(_ => _.Value <= now).Select(_ => _.Key).ToArray())
        {
            _seen.TryRemove(expired, out _);
        }

        // The memory of what ran is kept per control room, so one control plane cannot spend the request ids of another, and it has a ceiling:
        // a grant lives minutes, so a full memory means something is wrong and nothing more is run until it has emptied.
        if (_seen.Count >= MaximumRemembered || !_seen.TryAdd(controlRoom.Metadata.NamespaceProperty + "/" + controlRoom.Metadata.Name + "/" + request.RequestId, proof.ExpiresAt))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.Replayed, who);
        }

        return await Run(controlRoom, request, plan, who, namespaces, null, null, cancellationToken);
    }

    async Task<TunnelFrame> HandleUnderGrant(ControlRoom controlRoom, TunnelFrame request, PlannedOperation plan, ControlRoomGrant proof, Caller who, IReadOnlyList<string> namespaces, CancellationToken cancellationToken)
    {
        var operation = request.Operation;
        var namespaceName = controlRoom.Metadata.NamespaceProperty;
        var capability = ControlRoomCapabilities.ForOperation(operation);
        var open = operation == ControlRoomOperations.Describe;
        if (operation == ControlRoomOperations.PutGrant || (capability is null && !open))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.NotAllowed, who);
        }

        var key = ControlRoomGrantRegistry.KeyOf(namespaceName, proof.GrantId!);
        var resource = await store.Get(controlRoom, proof.GrantId!, cancellationToken);
        if (registry.WasRevoked(key))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.GrantRevoked, who, resource);
        }

        if (resource is null)
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.GrantNotFound, who);
        }

        var now = timeProvider.GetUtcNow();
        var record = ControlRoomGrantMapping.ToRecord(resource);
        var decision = open
            ? ControlRoomGrantAdmission.CheckActive(record, proof, now)
            : ControlRoomGrantAdmission.Check(record, proof, capability!.Name, ControlRoomTargets.Resource(plan.Target), now);
        if (!decision.Allowed)
        {
            return await RefuseAsync(controlRoom, request, decision.ErrorCode, who, resource);
        }

        // The owner can tighten the policy after a grant was given, and that applies to it at once.
        if (!open && !ControlRoomPolicy.Offers(controlRoom.Spec, capability!.Name))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.NotAllowed, who, resource);
        }

        // A holder revokes its own grant and no other.
        if (operation == ControlRoomOperations.RevokeGrant && !string.Equals(plan.Target, proof.GrantId, StringComparison.Ordinal))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.TargetNotGranted, who, resource);
        }

        var limit = decision.Granted?.Limits?.MaximumConcurrent is > 0 and var configured ? configured : DefaultConcurrentRequests;
        if (registry.CountRunning(key) >= limit)
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.TooManyRequests, who, resource);
        }

        if (!await store.RememberProof(resource, request.RequestId, proof.ExpiresAt, cancellationToken))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.Replayed, who, resource);
        }

        return await Run(controlRoom, request, plan, who, namespaces, resource, capability, cancellationToken);
    }

    async Task<TunnelFrame> Run(ControlRoom controlRoom, TunnelFrame request, PlannedOperation plan, Caller who, IReadOnlyList<string> namespaces, ControlRoomGrantResource? resource, ControlRoomCapability? capability, CancellationToken cancellationToken)
    {
        if (plan.Namespace.Length > 0 && !namespaces.Contains(plan.Namespace, StringComparer.Ordinal))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.NotAllowed, who, resource);
        }

        // What runs under a grant can be stopped by revoking it, so it runs on a token that the registry holds.
        using var running = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var key = resource is null ? null : ControlRoomGrantRegistry.KeyOf(resource.Metadata.NamespaceProperty, resource.Metadata.Name);

        // A holder's revoke must be able to finish revoking its own grant.
        using var registration = key is null || request.Operation == ControlRoomOperations.RevokeGrant
            ? null
            : registry.Register(key, capability?.Access == ControlRoomAccess.Write, running);
        if (key is not null && registry.WasRevoked(key))
        {
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.GrantRevoked, who, resource);
        }

        var writeInProgress = false;
        try
        {
            if (capability?.Access == ControlRoomAccess.Write)
            {
                running.Token.ThrowIfCancellationRequested();
                writeInProgress = true;
            }

            var (succeeded, answer, outcome) = await plan.Run(namespaces.Count > 0 && plan.Namespace.Length > 0 ? [plan.Namespace] : namespaces, running.Token);
            writeInProgress = false;
            if (!succeeded)
            {
                return await RefuseAsync(controlRoom, request, ControlRoomErrors.Failed, who, resource);
            }

            var frame = Answer(request, answer);
            var bounded = answer as IControlRoomBoundedAnswer;
            await Audit(controlRoom, resource, request, who, outcome, frame.Payload.Length, bounded?.Truncated ?? false, bounded?.Redacted ?? 0);
            Record(controlRoom, request, who.Person, outcome);
            return frame;
        }
        catch (OperationCanceledException) when (writeInProgress && cancellationToken.IsCancellationRequested)
        {
#pragma warning disable CA2000 // The using declaration disposes it, also when the cancellation is thrown again.
            using var auditDeadline = new CancellationTokenSource(_interruptedAuditTimeout);
#pragma warning restore CA2000
            try
            {
                await Audit(controlRoom, resource, request, who, "interrupted: result unknown", 0, false, 0, auditDeadline.Token);
            }
            catch (OperationCanceledException)
            {
                // An interrupted audit must not replace the cancellation of the original operation.
            }

            throw;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Not the tunnel and not the control plane: the grant was revoked or ended while this was running.
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.GrantRevoked, who, resource);
        }
        catch (ControlRoomRefusedException refused)
        {
            return await RefuseAsync(controlRoom, request, refused.Code, who, resource);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.OperationFailed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, request.Operation, exception);
            return await RefuseAsync(controlRoom, request, ControlRoomErrors.Failed, who, resource);
        }
    }

    /// <summary>
    /// Writes the audit record of a request. Every request leaves one, reads and refusals included: who asked, which agent did it, in which session, what it touched and what came of it.
    /// It is a Kubernetes Event on the grant, so the owner of the environment reads it with kubectl, and the control plane records its own side.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="resource">The grant, or null when the request was not under one.</param>
    /// <param name="request">The request.</param>
    /// <param name="who">The person, the agent and the session.</param>
    /// <param name="outcome">What came of it.</param>
    /// <param name="bytes">The size of the answer.</param>
    /// <param name="truncated">Whether the answer was cut.</param>
    /// <param name="redacted">How many values were masked.</param>
    /// <param name="cancellationToken">The audit's cancellation token, independent of the request.</param>
    /// <returns>Awaitable task.</returns>
    async Task Audit(ControlRoom controlRoom, ControlRoomGrantResource? resource, TunnelFrame request, Caller who, string outcome, int bytes, bool truncated, int redacted, CancellationToken cancellationToken = default)
    {
        if (resource is null)
        {
            return;
        }

        var message = string.Join(
            ' ',
            $"person={AuditId(who.Person)}",
            $"agent={AuditId(who.Agent)}",
            $"session={who.Session}",
            $"operation={request.Operation}",
            $"outcome={outcome}",
            $"bytes={bytes}",
            $"truncated={truncated}",
            $"redacted={redacted}");
        try
        {
            await cluster.RecordGrantEvent(resource, outcome.StartsWith("refused", StringComparison.Ordinal) ? "Warning" : "Normal", "Request", message, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The audit must not decide whether a read is answered; a failure to write it is reported where the operator logs.
            logger.OperationFailed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, "audit", exception);
        }
    }

    TunnelFrame Refuse(ControlRoom controlRoom, TunnelFrame request, string code, string subject)
    {
        Record(controlRoom, request, subject, "refused: " + code);
        return new() { Kind = TunnelFrameKind.Error, RequestId = request.RequestId, Operation = request.Operation, ErrorCode = code, Final = true };
    }

    async Task<TunnelFrame> RefuseAsync(ControlRoom controlRoom, TunnelFrame request, string code, Caller who, ControlRoomGrantResource? resource = null)
    {
        Record(controlRoom, request, who.Person, "refused: " + code);
        await Audit(controlRoom, resource, request, who, "refused: " + code, 0, false, 0);
        return new() { Kind = TunnelFrameKind.Error, RequestId = request.RequestId, Operation = request.Operation, ErrorCode = code, Final = true };
    }

    void Record(ControlRoom controlRoom, TunnelFrame request, string subject, string outcome) =>
        logger.OperationRan(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, request.Operation, AuditId(subject), outcome);

    /// <summary>
    /// Plans one operation.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="request">The request.</param>
    /// <param name="controlPlane">The certificate of the control plane.</param>
    /// <param name="identity">The identity of this environment.</param>
    /// <param name="version">The version of the operator.</param>
    /// <returns>The plan, or <see langword="null"/> when the payload is not valid.</returns>
    PlannedOperation? Plan(ControlRoom controlRoom, TunnelFrame request, X509Certificate2 controlPlane, string? identity, string version)
    {
        switch (request.Operation)
        {
            case ControlRoomOperations.Status:
                return new(string.Empty, string.Empty, async (namespaces, token) =>
                {
                    var workloads = await cluster.ListWorkloads(namespaces, token);
                    return (true, new ControlRoomStatusAnswer(version, timeProvider.GetUtcNow(), workloads), "reported " + workloads.Count + " workloads");
                });

            case ControlRoomOperations.RestartDeployment:
                var restart = ControlRoomJson.Read<RestartDeploymentRequest>(request.Payload);
                return restart is null || !IsNamespace(restart.Namespace) || !IsName(restart.Name)
                    ? null
                    : new(restart.Namespace + "/" + restart.Name, restart.Namespace, async (_, token) =>
                        await cluster.RestartDeployment(restart.Namespace, restart.Name, token)
                            ? (true, new { restarted = true }, "restarted " + restart.Namespace + "/" + restart.Name)
                            : (false, new { }, string.Empty));

            case ControlRoomOperations.ScaleDeployment:
                var scale = ControlRoomJson.Read<ScaleDeploymentRequest>(request.Payload);
                return scale is null || !IsNamespace(scale.Namespace) || !IsName(scale.Name) || scale.Replicas is < 0 or > ScaleDeploymentRequest.MaximumReplicas
                    ? null
                    : new(scale.Target(), scale.Namespace, async (_, token) =>
                        await cluster.ScaleDeployment(scale.Namespace, scale.Name, scale.Replicas, token)
                            ? (true, new { replicas = scale.Replicas }, $"scaled {scale.Namespace}/{scale.Name} to {scale.Replicas}")
                            : (false, new { }, string.Empty));

            case ControlRoomOperations.DeleteEvictedPods:
                var evicted = ControlRoomJson.Read<DeleteEvictedPodsRequest>(request.Payload);
                return evicted is null || !IsNamespace(evicted.Namespace)
                    ? null
                    : new(evicted.Namespace, evicted.Namespace, async (_, token) =>
                    {
                        var deleted = await cluster.DeleteEvictedPods(evicted.Namespace, token);
                        return (true, new { deleted }, $"deleted {deleted} evicted pods in {evicted.Namespace}");
                    });

            case ControlRoomOperations.RunJob:
                var job = ControlRoomJson.Read<RunJobRequest>(request.Payload);
                return job is null || !IsNamespace(job.Namespace) || !IsName(job.CronJob)
                    ? null
                    : new(job.Namespace + "/" + job.CronJob, job.Namespace, async (_, token) =>
                        await cluster.RunJob(job.Namespace, job.CronJob, request.RequestId, token) is { } started
                            ? (true, new { job = started }, $"started {job.Namespace}/{started}")
                            : (false, new { }, string.Empty));

            case ControlRoomOperations.Metrics:
                var metrics = ControlRoomJson.Read<MetricsRequest>(request.Payload) ?? new MetricsRequest(string.Empty);
                return new(metrics.Namespace ?? string.Empty, metrics.Namespace ?? string.Empty, async (namespaces, token) =>
                {
                    var usage = await cluster.ListPodUsage(namespaces, token);
                    var heaviest = (usage ?? []).OrderByDescending(pod => pod.CpuMillis).Take(MetricsRequest.MaximumPods + 1).ToList();
                    var truncated = heaviest.Count > MetricsRequest.MaximumPods;
                    return (true, new ControlRoomMetricsAnswer(timeProvider.GetUtcNow(), usage is not null, truncated, [.. heaviest.Take(MetricsRequest.MaximumPods)]), "reported the usage of " + heaviest.Count + " pods");
                });

            default:
                return planner.Plan(controlRoom, request, controlPlane, identity, version);
        }
    }

    sealed record Caller(string Person, string Agent, string Session);
}
