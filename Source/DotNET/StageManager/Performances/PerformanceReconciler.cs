// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Brings a Performance into the cluster, or says why it cannot be. Nothing is applied until everything the Performance needs is in hand.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="preparation">The preparation that gates the rollout.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class PerformanceReconciler(IClusterResources cluster, PerformancePreparation preparation, TimeProvider time, ILogger<PerformanceReconciler> logger)
{
    /// <summary>
    /// Reconciles the Performance and writes its status.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The phase the Performance ended in.</returns>
    public async Task<PerformancePhase> ReconcileAsync(Performance performance, CancellationToken cancellationToken)
    {
        performance.Status ??= new();
        var status = new PerformanceStatusBuilder(performance, time);
        var now = time.GetUtcNow();
        if (LifetimeClock.IsExpired(performance.Spec, now))
        {
            await ExpireAsync(performance, status, cancellationToken);
        }
        else
        {
            var prepared = await preparation.PrepareAsync(performance, status, cancellationToken);
            if (prepared is not null)
            {
                await RollOutAsync(performance, prepared, status, cancellationToken);
            }

            UsageAccumulator.Add(performance.Status, await cluster.GetUsageAsync(performance.Metadata.NamespaceProperty, performance.Metadata.Name, cancellationToken), now);
        }

        status.Write();
        await cluster.UpdateStatusAsync(performance, cancellationToken);
        logger.PerformancePhase(performance.Metadata.NamespaceProperty, performance.Metadata.Name, status.Phase);
        return status.Phase;
    }

    static string ComponentConditionType(string component) => component switch
    {
        "authproxy" => "AuthProxyReady",
        "ante" => "AnteReady",
        IdentityContract.Name => "IdentityReady",
        _ => "ApplicationReady"
    };

    async Task RollOutAsync(Performance performance, PreparedPerformance prepared, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = PerformanceNames.For(performance);
        var @namespace = performance.Metadata.NamespaceProperty;
        var spec = performance.Spec;

        var stored = SigningKeyState.Deserialize(await cluster.GetSecretValueAsync(@namespace, names.SigningKeysSecret, SigningKeyState.SecretKey, cancellationToken));
        var signedHop = ForwardedIdentityContract.IsSigned(spec) ? BackendHosts.For(performance) : null;
        var identity = spec.Identity.Enabled ? IdentityHosts.For(performance) : null;
        var keys = SigningKeys.Ensure(stored, spec.SigningKeys.Rotation, spec.SigningKeys.RetainPrevious, signedHop, identity, time.GetUtcNow());

        // A hop that is no longer signed keeps its material in the stored state until its shared Secret is deleted, so a delete that fails is tried again and no key is left behind.
        var retiring = stored?.ForwardedIdentity is not null && keys.ForwardedIdentity is null;
        var kept = retiring ? keys with { ForwardedIdentity = stored!.ForwardedIdentity } : keys;
        await StoreSigningKeysAsync(performance, names, stored, kept, cancellationToken);

        performance.Status.SigningKeys = new()
        {
            InvitationKeyId = keys.Invitation.Current.KeyId,
            AttestationKeyId = keys.Attestation.Current.KeyId,
            ForwardedIdentityKeyId = keys.ForwardedIdentity?.Current.KeyId ?? string.Empty,
            ObservedRotation = keys.Rotation,
            PinnedPreviousKeys = keys.Invitation.Previous.Count + keys.Attestation.Previous.Count
        };

        PublishedRelease? target = null;
        PublishedInputs? published = null;
        if (prepared.Storage is not null)
        {
            target = PublishedRelease.Of(spec);
            published = new(prepared.Storage, prepared.NotesToken, RolloutTracker.ToDeploy(performance.Status, target));
        }

        var desired = DesiredPerformanceBuilder.Build(performance, prepared.Connection, prepared.Environment, keys, published, prepared.ReadSide);
        foreach (var secret in desired.Secrets)
        {
            await cluster.ApplyAsync(secret, cancellationToken);
        }

        if (desired.NetworkPolicy is not null)
        {
            await cluster.ApplyAsync(desired.NetworkPolicy, cancellationToken);
        }

        // A policy that is no longer asked for must go: left behind, it would keep the pods isolated.
        if (desired.EgressPolicy is not null)
        {
            await cluster.ApplyAsync(desired.EgressPolicy, cancellationToken);
        }
        else
        {
            await cluster.DeleteAsync<V1NetworkPolicy>(performance.Metadata.NamespaceProperty, PerformanceNames.For(performance).EgressPolicy, cancellationToken);
        }

        if (desired.AuthProxyEgressPolicy is not null)
        {
            await cluster.ApplyAsync(desired.AuthProxyEgressPolicy, cancellationToken);
        }
        else
        {
            await cluster.DeleteAsync<V1NetworkPolicy>(performance.Metadata.NamespaceProperty, PerformanceNames.For(performance).AuthProxyEgressPolicy, cancellationToken);
        }

        foreach (var service in desired.Services)
        {
            await cluster.ApplyAsync(service, cancellationToken);
        }

        // The replicas' Service goes when sticky routing is turned off, so nothing keeps naming the pods.
        if (!DesiredPerformanceBuilder.StickyRoutingRuns(performance))
        {
            await cluster.DeleteAsync<V1Service>(performance.Metadata.NamespaceProperty, PerformanceNames.For(performance).ApplicationReplicas, cancellationToken);
        }

        foreach (var deployment in desired.Deployments)
        {
            await cluster.ApplyAsync(deployment, cancellationToken);
        }

        if (desired.Ingress is not null)
        {
            await cluster.ApplyAsync(desired.Ingress, cancellationToken);
        }

        // The workloads already run on the plain hop with the lock closed, so a Secret that cannot be deleted leaves nothing open.
        var retired = !retiring || await RetireSignedHopAsync(performance, names, kept, keys, status, cancellationToken);

        var allReady = true;
        var applicationReady = false;
        foreach (var deployment in desired.Deployments)
        {
            var readiness = await cluster.GetDeploymentReadinessAsync(@namespace, deployment.Metadata.Name, cancellationToken);
            var ready = readiness?.IsReady ?? false;
            allReady &= ready;
            applicationReady |= ready && deployment.Metadata.Name == names.Application;
            var component = deployment.Metadata.Labels["app.kubernetes.io/name"];
            status.Set(ComponentConditionType(component), ready, ready ? "Ready" : "NotReady", ready ? $"{deployment.Metadata.Name} is ready." : $"{deployment.Metadata.Name} has {readiness?.Ready ?? 0} of {readiness?.Desired ?? 0} replicas ready.");
        }

        if (published is not null && target is not null)
        {
            RolloutTracker.Observe(performance.Status, published.Release, target, applicationReady, time.GetUtcNow(), TimeSpan.FromSeconds(spec.Application.Published!.RolloutTimeoutSeconds));
            var held = published.Release != target;
            status.Set(
                "RolloutSucceeded",
                !held,
                held ? "RolledBack" : "RolledOut",
                held ? $"Version {target.Version} failed and version {published.Release.Version} keeps running." : $"Version {target.Version} is the version asked for.");
        }

        status.Applied(allReady && retired);
    }

    async Task StoreSigningKeysAsync(Performance performance, PerformanceNames names, SigningKeyState? stored, SigningKeyState keys, CancellationToken cancellationToken)
    {
        if (stored is not null && string.Equals(stored.Serialize(), keys.Serialize(), StringComparison.Ordinal))
        {
            return;
        }

        var secret = SecretFactory.Create(performance, names.SigningKeysSecret, "signing-keys", new Dictionary<string, string> { [SigningKeyState.SecretKey] = keys.Serialize() });
        await cluster.ApplyAsync(secret, cancellationToken);
    }

    async Task<bool> RetireSignedHopAsync(Performance performance, PerformanceNames names, SigningKeyState kept, SigningKeyState keys, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var @namespace = performance.Metadata.NamespaceProperty;
        try
        {
            await cluster.DeleteAsync<V1Secret>(@namespace, names.ForwardedIdentitySecret, cancellationToken);
        }
        catch (k8s.Autorest.HttpOperationException exception)
        {
            logger.SignedHopSecretNotDeleted(@namespace, performance.Metadata.Name, exception.Response?.StatusCode);
            status.Set("SignedHopRemoved", false, "SecretNotDeleted", $"The hop to the application is plain and the rehearsal lock is closed, but the Secret {names.ForwardedIdentitySecret} could not be deleted. Its key is kept until it is.");
            return false;
        }

        await StoreSigningKeysAsync(performance, names, kept, keys, cancellationToken);
        status.Set("SignedHopRemoved", true, "SecretDeleted", $"The Secret {names.ForwardedIdentitySecret} is deleted and its key is forgotten.");
        return true;
    }

    async Task ExpireAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = PerformanceNames.For(performance);
        var @namespace = performance.Metadata.NamespaceProperty;
        var spec = performance.Spec;

        // The route goes first, so nothing reaches the workloads while they stop.
        if (spec.Ingress.Enabled)
        {
            await cluster.DeleteAsync<V1Ingress>(@namespace, names.Ingress, cancellationToken);
        }

        if (!GatewayMode.IsGateway(spec))
        {
            await cluster.ScaleDeploymentAsync(@namespace, names.Application, 0, cancellationToken);
        }

        if (spec.AuthProxy.Enabled)
        {
            await cluster.ScaleDeploymentAsync(@namespace, names.AuthProxy, 0, cancellationToken);
        }

        if (spec.Onboarding.Enabled)
        {
            await cluster.ScaleDeploymentAsync(@namespace, names.Ante, 0, cancellationToken);
        }

        if (spec.Identity.Enabled)
        {
            await cluster.ScaleDeploymentAsync(@namespace, names.Identity, 0, cancellationToken);
        }

        performance.Status.RunningVersion = string.Empty;
        performance.Status.Rollout = null;
        status.Expire();
    }
}
