// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.Performances;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The <see cref="IControlRoomCluster"/> that talks to the Kubernetes API.
/// </summary>
/// <param name="client">The <see cref="IKubernetesClient"/>.</param>
/// <param name="resources">The <see cref="IClusterResources"/>.</param>
/// <param name="watchdog">The settings of the operator's watchdog, which say where it records what it published.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomCluster(IKubernetesClient client, IClusterResources resources, Watchdogs.WatchdogSettings watchdog, TimeProvider timeProvider) : IControlRoomCluster
{
    const string RestartedAt = "kubectl.kubernetes.io/restartedAt";

    /// <inheritdoc/>
    public Task<string?> GetSecretValue(string @namespace, string name, string key, CancellationToken cancellationToken) =>
        resources.GetSecretValueAsync(@namespace, name, key, cancellationToken);

    /// <inheritdoc/>
    public async Task RemoveSecretKey(string @namespace, string name, string key, IReadOnlyDictionary<string, string> notes, CancellationToken cancellationToken)
    {
        var secret = await client.GetAsync<V1Secret>(name, @namespace, cancellationToken);
        if (secret is null)
        {
            return;
        }

        secret.Data ??= new Dictionary<string, byte[]>(StringComparer.Ordinal);
        secret.Data.Remove(key);
        secret.StringData?.Remove(key);
        foreach (var (note, value) in notes)
        {
            secret.Data[note] = Encoding.UTF8.GetBytes(value);
        }

        await client.UpdateAsync(secret, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task WriteSecret(string @namespace, string name, IReadOnlyDictionary<string, string> values, ControlRoom? owner, CancellationToken cancellationToken)
    {
        if (owner is not null
            && await client.GetAsync<V1Secret>(name, @namespace, cancellationToken) is { } existing
            && existing.Metadata.OwnerReferences?.Any(_ => string.Equals(_.Uid, owner.Metadata.Uid, StringComparison.Ordinal)) != true)
        {
            throw new InvalidOperationException($"The Secret '{name}' exists and does not belong to this control room, so it is not written to. Name another Secret, or remove that one.");
        }

        var secret = new V1Secret
        {
            ApiVersion = "v1",
            Kind = "Secret",
            Metadata = new() { Name = name, NamespaceProperty = @namespace },
            Type = "Opaque",
            Data = values.ToDictionary(_ => _.Key, _ => Encoding.UTF8.GetBytes(_.Value), StringComparer.Ordinal)
        };
        if (owner is not null)
        {
            secret.Metadata.OwnerReferences =
            [
                new()
                {
                    ApiVersion = owner.ApiVersion,
                    Kind = owner.Kind,
                    Name = owner.Metadata.Name,
                    Uid = owner.Metadata.Uid
                }
            ];
        }

        await resources.ApplyAsync(secret, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ControlRoomWorkload>> ListWorkloads(IEnumerable<string> namespaces, CancellationToken cancellationToken)
    {
        var workloads = new List<ControlRoomWorkload>();
        foreach (var @namespace in namespaces.Distinct(StringComparer.Ordinal))
        {
            foreach (var deployment in await client.ListAsync<V1Deployment>(@namespace, cancellationToken: cancellationToken))
            {
                workloads.Add(new(@namespace, deployment.Metadata.Name, "Deployment", deployment.Spec?.Replicas ?? 1, deployment.Status?.ReadyReplicas ?? 0));
            }

            foreach (var set in await client.ListAsync<V1StatefulSet>(@namespace, cancellationToken: cancellationToken))
            {
                workloads.Add(new(@namespace, set.Metadata.Name, "StatefulSet", set.Spec?.Replicas ?? 1, set.Status?.ReadyReplicas ?? 0));
            }
        }

        return workloads;
    }

    /// <inheritdoc/>
    public async Task<bool> RestartDeployment(string @namespace, string name, CancellationToken cancellationToken)
    {
        var deployment = await client.GetAsync<V1Deployment>(name, @namespace, cancellationToken);
        if (deployment?.Spec?.Template is null)
        {
            return false;
        }

        deployment.Spec.Template.Metadata ??= new();
        deployment.Spec.Template.Metadata.Annotations ??= new Dictionary<string, string>();
        deployment.Spec.Template.Metadata.Annotations[RestartedAt] = timeProvider.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
        await client.UpdateAsync(deployment, cancellationToken);
        return true;
    }

    /// <inheritdoc/>
    public async Task<bool> ScaleDeployment(string @namespace, string name, int replicas, CancellationToken cancellationToken)
    {
        var deployment = await client.GetAsync<V1Deployment>(name, @namespace, cancellationToken);
        if (deployment?.Spec is null)
        {
            return false;
        }

        if (deployment.Spec.Replicas != replicas)
        {
            deployment.Spec.Replicas = replicas;
            await client.UpdateAsync(deployment, cancellationToken);
        }

        return true;
    }

    /// <inheritdoc/>
    public async Task<int> DeleteEvictedPods(string @namespace, CancellationToken cancellationToken)
    {
        var deleted = 0;
        foreach (var pod in await client.ListAsync<V1Pod>(@namespace, cancellationToken: cancellationToken))
        {
            if (pod.Status?.Phase == "Failed" && pod.Status.Reason == "Evicted")
            {
                await client.DeleteAsync(pod, cancellationToken);
                deleted++;
            }
        }

        return deleted;
    }

    /// <inheritdoc/>
    public async Task<string?> RunJob(string @namespace, string cronJob, string runId, CancellationToken cancellationToken)
    {
        var source = await client.GetAsync<V1CronJob>(cronJob, @namespace, cancellationToken);
        if (source?.Spec?.JobTemplate?.Spec is null
            || source.Metadata.Labels is not { } labels
            || !labels.TryGetValue(RunJobRequest.RemedyLabel, out var marked)
            || marked != "true")
        {
            return null;
        }

        var name = $"{cronJob}-remedy-{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(runId)))[..8]}";
        if (name.Length > 63)
        {
            name = name[^63..].TrimStart('-', '.');
        }

        if (await client.GetAsync<V1Job>(name, @namespace, cancellationToken) is not null)
        {
            return name;
        }

        var template = source.Spec.JobTemplate;
        var jobLabels = new Dictionary<string, string>(template.Metadata?.Labels ?? new Dictionary<string, string>(), StringComparer.Ordinal)
        {
            [RunJobRequest.RemedyOfLabel] = cronJob
        };
        await client.CreateAsync(
            new V1Job
            {
                ApiVersion = "batch/v1",
                Kind = "Job",
                Metadata = new()
                {
                    Name = name,
                    NamespaceProperty = @namespace,
                    Labels = jobLabels,
                    OwnerReferences = [new() { ApiVersion = "batch/v1", Kind = "CronJob", Name = cronJob, Uid = source.Metadata.Uid }]
                },
                Spec = template.Spec
            },
            cancellationToken);
        return name;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ControlRoomPodUsage>?> ListPodUsage(IEnumerable<string> namespaces, CancellationToken cancellationToken)
    {
        var usage = new List<ControlRoomPodUsage>();
        foreach (var @namespace in namespaces.Distinct(StringComparer.Ordinal))
        {
            IList<Performances.PodMetrics> pods;
            try
            {
                pods = await client.ListAsync<Performances.PodMetrics>(@namespace, cancellationToken: cancellationToken);
            }
            catch (k8s.Autorest.HttpOperationException)
            {
                // The metrics API is an add-on; a cluster without it has no usage to report.
                return null;
            }

            foreach (var pod in pods)
            {
                var containers = pod.Containers;
                usage.Add(new(
                    @namespace,
                    pod.Metadata.Name,
                    (long)Math.Round(containers.Sum(container => container.Usage.TryGetValue("cpu", out var cpu) ? (double)cpu.ToDecimal() : 0) * 1000, MidpointRounding.AwayFromZero),
                    (long)containers.Sum(container => container.Usage.TryGetValue("memory", out var memory) ? (double)memory.ToDecimal() : 0)));
            }
        }

        return usage;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ControlRoomFinding>> ListOpenFindings(CancellationToken cancellationToken)
    {
        var published = Watchdogs.WatchdogPublished.Parse(await resources.GetConfigMapValueAsync(watchdog.Namespace, watchdog.PublishedConfigMap, Watchdogs.WatchdogPublished.Key, cancellationToken));
        return [.. published.Open.Select(open => new ControlRoomFinding(open.Key, open.Value.Severity, open.Value.FirstSeen))];
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ControlRoom>> ListControlRooms(CancellationToken cancellationToken) =>
        [.. await client.ListAsync<ControlRoom>(cancellationToken: cancellationToken)];

    /// <inheritdoc/>
    public async Task UpdateStatus(ControlRoom controlRoom, CancellationToken cancellationToken) =>
        await client.UpdateStatusAsync(controlRoom, cancellationToken);
}
