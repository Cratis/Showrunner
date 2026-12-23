// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Showrunner.Operations.Kubernetes.Rest;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// Reads what the planner needs from the cluster: the Deployments the operator renders for Performances with their ReplicaSets, and the images the
/// containers on one node use. It only reads.
/// </summary>
/// <param name="api">The API.</param>
public sealed class WorkloadReader(KubernetesRest api)
{
    /// <summary>
    /// The label every object of a Performance carries, which is how the job knows what the operator runs.
    /// </summary>
    public const string PerformanceLabel = "showrunner.cratis.io/performance";

    /// <summary>
    /// The annotation of a Deployment that says how many versions of its images to keep, written by the operator from the Performance.
    /// </summary>
    public const string RetentionAnnotation = "showrunner.cratis.io/image-retention";

    const string RevisionAnnotation = "deployment.kubernetes.io/revision";

    /// <summary>
    /// Builds the workloads from the lists the API gave.
    /// </summary>
    /// <param name="deployments">The DeploymentList.</param>
    /// <param name="replicaSets">The ReplicaSetList.</param>
    /// <returns>The workloads.</returns>
    public static IReadOnlyList<ManagedWorkload> Workloads(JsonElement? deployments, JsonElement? replicaSets)
    {
        var revisions = new Dictionary<string, List<WorkloadRevision>>(StringComparer.Ordinal);
        foreach (var set in Items(replicaSets))
        {
            var owner = Owner(set);
            if (owner is null || !long.TryParse(Annotation(set, RevisionAnnotation), out var number))
            {
                continue;
            }

            var key = $"{Namespace(set)}/{owner}";
            if (!revisions.TryGetValue(key, out var list))
            {
                revisions[key] = list = [];
            }

            list.Add(new WorkloadRevision(number, PodImages(set.GetProperty("spec"))));
        }

        var workloads = new List<ManagedWorkload>();
        foreach (var deployment in Items(deployments))
        {
            var name = $"{Namespace(deployment)}/{deployment.GetProperty("metadata").GetProperty("name").GetString()}";
            int? keep = int.TryParse(Annotation(deployment, RetentionAnnotation), out var kept) && kept > 0 ? kept : null;
            workloads.Add(new ManagedWorkload(name, keep, revisions.TryGetValue(name, out var found) ? found : []));
        }

        return workloads;
    }

    /// <summary>
    /// Takes the images the containers use out of a PodList.
    /// </summary>
    /// <param name="pods">The list.</param>
    /// <returns>The references and image ids.</returns>
    public static IReadOnlyCollection<string> Running(JsonElement pods)
    {
        var running = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pod in Items(pods))
        {
            if (pod.TryGetProperty("status", out var status) && status.TryGetProperty("phase", out var phase) && (phase.GetString() == "Succeeded" || phase.GetString() == "Failed"))
            {
                continue;
            }

            if (pod.TryGetProperty("spec", out var spec))
            {
                foreach (var image in PodImages(spec))
                {
                    running.Add(image);
                }
            }

            if (status.ValueKind == JsonValueKind.Object)
            {
                foreach (var list in new[] { "containerStatuses", "initContainerStatuses" })
                {
                    if (!status.TryGetProperty(list, out var statuses))
                    {
                        continue;
                    }

                    foreach (var container in statuses.EnumerateArray())
                    {
                        foreach (var property in new[] { "image", "imageID" })
                        {
                            if (container.TryGetProperty(property, out var value) && value.GetString() is { Length: > 0 } text)
                            {
                                running.Add(text);
                            }
                        }
                    }
                }
            }
        }

        return running;
    }

    /// <summary>
    /// Reads the Deployments of Performances with their ReplicaSets.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The workloads.</returns>
    public async Task<IReadOnlyList<ManagedWorkload>> Workloads(CancellationToken cancellationToken)
    {
        using var deployments = await api.Get($"/apis/apps/v1/deployments?labelSelector={Uri.EscapeDataString(PerformanceLabel)}", "deployments", cancellationToken);
        using var replicaSets = await api.Get($"/apis/apps/v1/replicasets?labelSelector={Uri.EscapeDataString(PerformanceLabel)}", "replica sets", cancellationToken);
        return Workloads(deployments?.RootElement, replicaSets?.RootElement);
    }

    /// <summary>
    /// Reads the images the containers on a node use.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The references and image ids, exactly as the pods report them.</returns>
    public async Task<IReadOnlyCollection<string>> Running(string node, CancellationToken cancellationToken)
    {
        using var pods = await api.Get($"/api/v1/pods?fieldSelector={Uri.EscapeDataString($"spec.nodeName={node}")}", "pods on the node", cancellationToken);
        return pods is null ? [] : Running(pods.RootElement);
    }

    static List<string> PodImages(JsonElement specOrReplicaSetSpec)
    {
        var pod = specOrReplicaSetSpec.TryGetProperty("template", out var template) && template.TryGetProperty("spec", out var inner) ? inner : specOrReplicaSetSpec;
        var images = new List<string>();
        foreach (var list in new[] { "containers", "initContainers" })
        {
            if (!pod.TryGetProperty(list, out var containers))
            {
                continue;
            }

            foreach (var container in containers.EnumerateArray())
            {
                if (container.TryGetProperty("image", out var image) && image.GetString() is { Length: > 0 } text)
                {
                    images.Add(text);
                }
            }
        }

        return images;
    }

    static List<JsonElement> Items(JsonElement? list) =>
        list is { ValueKind: JsonValueKind.Object } value && value.TryGetProperty("items", out var items) ? [.. items.EnumerateArray()] : [];

    static string Namespace(JsonElement item) => item.GetProperty("metadata").TryGetProperty("namespace", out var value) ? value.GetString() ?? string.Empty : string.Empty;

    static string? Annotation(JsonElement item, string name) =>
        item.GetProperty("metadata").TryGetProperty("annotations", out var annotations) && annotations.TryGetProperty(name, out var value) ? value.GetString() : null;

    static string? Owner(JsonElement item)
    {
        if (!item.GetProperty("metadata").TryGetProperty("ownerReferences", out var owners))
        {
            return null;
        }

        foreach (var owner in owners.EnumerateArray())
        {
            if (owner.TryGetProperty("kind", out var kind) && kind.GetString() == "Deployment")
            {
                return owner.GetProperty("name").GetString();
            }
        }

        return null;
    }
}
