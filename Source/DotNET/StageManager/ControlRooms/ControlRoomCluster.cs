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
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomCluster(IKubernetesClient client, IClusterResources resources, TimeProvider timeProvider) : IControlRoomCluster
{
    const string RestartedAt = "kubectl.kubernetes.io/restartedAt";

    /// <inheritdoc/>
    public Task<string?> GetSecretValue(string @namespace, string name, string key, CancellationToken cancellationToken) =>
        resources.GetSecretValueAsync(@namespace, name, key, cancellationToken);

    /// <inheritdoc/>
    public Task WriteSecret(string @namespace, string name, IReadOnlyDictionary<string, string> values, ControlRoom? owner, CancellationToken cancellationToken)
    {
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

        return resources.ApplyAsync(secret, cancellationToken);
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
    public async Task<IReadOnlyList<ControlRoom>> ListControlRooms(CancellationToken cancellationToken) =>
        [.. await client.ListAsync<ControlRoom>(cancellationToken: cancellationToken)];

    /// <inheritdoc/>
    public async Task UpdateStatus(ControlRoom controlRoom, CancellationToken cancellationToken) =>
        await client.UpdateStatusAsync(controlRoom, cancellationToken);
}
