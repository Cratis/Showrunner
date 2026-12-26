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
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomDispatcher(IControlRoomCluster cluster, TimeProvider timeProvider, ILogger<ControlRoomDispatcher> logger)
{
    const int MaximumRemembered = 10_000;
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

        if (!controlRoom.Spec.AllowedOperations.Contains(operation, StringComparer.Ordinal))
        {
            return Refuse(controlRoom, request, ControlRoomErrors.NotAllowed, string.Empty);
        }

        var plan = Plan(request, version);
        if (plan is null)
        {
            return Refuse(controlRoom, request, ControlRoomErrors.InvalidRequest, string.Empty);
        }

        var grant = ControlRoomGrants.Verify(request.Grant, controlPlane, request.RequestId, operation, plan.Target, timeProvider.GetUtcNow(), identity, request.Payload ?? []);
        if (grant is null)
        {
            return Refuse(controlRoom, request, ControlRoomErrors.NoGrant, string.Empty);
        }

        // A grant is good for one delivery of its request: a request id that was already run is refused, until the grant itself has expired and could not be used anyway.
        var now = timeProvider.GetUtcNow();
        foreach (var expired in _seen.Where(_ => _.Value <= now).Select(_ => _.Key).ToArray())
        {
            _seen.TryRemove(expired, out _);
        }

        // The memory of what ran is kept per control room, so one control plane cannot spend the request ids of another, and it has a ceiling:
        // a grant lives minutes, so a full memory means something is wrong and nothing more is run until it has emptied.
        if (_seen.Count >= MaximumRemembered || !_seen.TryAdd(controlRoom.Metadata.NamespaceProperty + "/" + controlRoom.Metadata.Name + "/" + request.RequestId, grant.ExpiresAt))
        {
            return Refuse(controlRoom, request, ControlRoomErrors.Replayed, grant.Subject);
        }

        var namespaces = ControlRoomNames.Namespaces(controlRoom);
        if (plan.Namespace.Length > 0 && !namespaces.Contains(plan.Namespace, StringComparer.Ordinal))
        {
            return Refuse(controlRoom, request, ControlRoomErrors.NotAllowed, grant.Subject);
        }

        try
        {
            var (succeeded, answer, outcome) = await plan.Run(namespaces.Count > 0 && plan.Namespace.Length > 0 ? [plan.Namespace] : namespaces, cancellationToken);
            if (!succeeded)
            {
                return Refuse(controlRoom, request, ControlRoomErrors.Failed, grant.Subject);
            }

            Record(controlRoom, request, grant.Subject, outcome);
            return Answer(request, answer);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.OperationFailed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, operation, exception);
            return Refuse(controlRoom, request, ControlRoomErrors.Failed, grant.Subject);
        }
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

    TunnelFrame Refuse(ControlRoom controlRoom, TunnelFrame request, string code, string subject)
    {
        Record(controlRoom, request, subject, "refused: " + code);
        return new() { Kind = TunnelFrameKind.Error, RequestId = request.RequestId, Operation = request.Operation, ErrorCode = code, Final = true };
    }

    void Record(ControlRoom controlRoom, TunnelFrame request, string subject, string outcome) =>
        logger.OperationRan(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, request.Operation, AuditId(subject), outcome);

    /// <summary>
    /// Plans one operation.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="version">The version of the operator.</param>
    /// <returns>The plan, or <see langword="null"/> when the payload is not valid.</returns>
    PlannedOperation? Plan(TunnelFrame request, string version)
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

            case ControlRoomOperations.Findings:
                return new(string.Empty, string.Empty, async (_, token) =>
                {
                    var open = await cluster.ListOpenFindings(token);
                    var ordered = open.OrderByDescending(finding => finding.Severity == "Critical").ThenBy(finding => finding.FirstSeen).Take(ControlRoomFindingsAnswer.Maximum + 1).ToList();
                    return (true, new ControlRoomFindingsAnswer(timeProvider.GetUtcNow(), [.. ordered.Take(ControlRoomFindingsAnswer.Maximum)], ordered.Count > ControlRoomFindingsAnswer.Maximum), "reported " + ordered.Count + " open findings");
                });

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
                return null;
        }
    }

    sealed record PlannedOperation(string Target, string Namespace, Func<IEnumerable<string>, CancellationToken, Task<(bool Succeeded, object Answer, string Outcome)>> Run);
}
