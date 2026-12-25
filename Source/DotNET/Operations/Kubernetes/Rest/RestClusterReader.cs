// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Operations.Cluster;

namespace Cratis.Showrunner.Operations.Kubernetes.Rest;

/// <summary>
/// An <see cref="IClusterReader"/> over <see cref="KubernetesRest"/>. It only reads, and it needs no Kubernetes client, so a native watchdog can use it.
/// </summary>
/// <param name="api">The API.</param>
public sealed class RestClusterReader(KubernetesRest api) : IClusterReader
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PodInfo>> ListPods(string? @namespace, string? labelSelector, CancellationToken cancellationToken)
    {
        var path = @namespace is null ? "/api/v1/pods" : $"/api/v1/namespaces/{Uri.EscapeDataString(@namespace)}/pods";
        if (!string.IsNullOrEmpty(labelSelector))
        {
            path += $"?labelSelector={Uri.EscapeDataString(labelSelector)}";
        }

        using var list = await api.Get(path, "pods", cancellationToken);
        return list is null ? [] : ClusterJson.Pods(list.RootElement);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<NodeInfo>> ListNodes(CancellationToken cancellationToken)
    {
        using var list = await api.Get("/api/v1/nodes", "nodes", cancellationToken);
        return list is null ? [] : ClusterJson.Nodes(list.RootElement);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<VolumeUsage>> GetVolumeUsage(string node, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var timeLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeLimit.CancelAfter(timeout);
        return KubernetesMapper.VolumeUsage(await api.GetText($"/api/v1/nodes/{Uri.EscapeDataString(node)}/proxy/stats/summary", "kubelet summary", timeLimit.Token));
    }

    /// <inheritdoc/>
    public async Task<NodeStats> GetNodeStats(string node, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var timeLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeLimit.CancelAfter(timeout);
        return KubernetesMapper.NodeStats(await api.GetText($"/api/v1/nodes/{Uri.EscapeDataString(node)}/proxy/stats/summary", "kubelet summary", timeLimit.Token));
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ClaimInfo>> ListClaims(CancellationToken cancellationToken)
    {
        using var list = await api.Get("/api/v1/persistentvolumeclaims", "persistent volume claims", cancellationToken);
        return list is null ? [] : ClusterJson.Claims(list.RootElement);
    }

    /// <inheritdoc/>
    public async Task<CronJobInfo?> GetCronJob(string @namespace, string name, CancellationToken cancellationToken)
    {
        using var cronJob = await api.Get($"/apis/batch/v1/namespaces/{Uri.EscapeDataString(@namespace)}/cronjobs/{Uri.EscapeDataString(name)}", $"CronJob {name}", cancellationToken);
        return cronJob is null ? null : ClusterJson.CronJob(cronJob.RootElement);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<JobInfo>> ListJobs(string @namespace, CancellationToken cancellationToken)
    {
        using var list = await api.Get($"/apis/batch/v1/namespaces/{Uri.EscapeDataString(@namespace)}/jobs", "jobs", cancellationToken);
        return list is null ? [] : ClusterJson.Jobs(list.RootElement);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<CertificateInfo>> ListCertificates(CancellationToken cancellationToken)
    {
        using var list = await api.Get("/apis/cert-manager.io/v1/certificates", "certificates", cancellationToken);
        return list is null ? [] : KubernetesMapper.Certificates(list.RootElement);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PbmBackupInfo>> ListPbmBackups(string @namespace, CancellationToken cancellationToken)
    {
        using var list = await api.Get($"/apis/psmdb.percona.com/v1/namespaces/{Uri.EscapeDataString(@namespace)}/perconaservermongodbbackups", "PBM backups", cancellationToken);
        return list is null ? [] : KubernetesMapper.PbmBackups(list.RootElement);
    }
}
