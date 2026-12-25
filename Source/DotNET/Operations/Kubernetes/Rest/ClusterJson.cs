// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json;
using Cratis.Showrunner.Operations.Cluster;

namespace Cratis.Showrunner.Operations.Kubernetes.Rest;

/// <summary>
/// Maps the JSON the Kubernetes API answers with to the watchdog's own types. It reads <see cref="JsonElement"/>s, so it needs neither the
/// Kubernetes client nor reflection, and a native watchdog can use it.
/// </summary>
internal static class ClusterJson
{
    /// <summary>
    /// Maps the pods of a pod list.
    /// </summary>
    /// <param name="list">The JSON of the list.</param>
    /// <returns>The pods.</returns>
    internal static IReadOnlyList<PodInfo> Pods(JsonElement list) => [.. Items(list).Select(Pod)];

    /// <summary>
    /// Maps the nodes of a node list.
    /// </summary>
    /// <param name="list">The JSON of the list.</param>
    /// <returns>The nodes.</returns>
    internal static IReadOnlyList<NodeInfo> Nodes(JsonElement list) => [.. Items(list).Select(Node)];

    /// <summary>
    /// Maps the claims of a persistent volume claim list.
    /// </summary>
    /// <param name="list">The JSON of the list.</param>
    /// <returns>The claims.</returns>
    internal static IReadOnlyList<ClaimInfo> Claims(JsonElement list) => [.. Items(list).Select(claim => new ClaimInfo(
        Text(Property(claim, "metadata"), "namespace") ?? string.Empty,
        Text(Property(claim, "metadata"), "name") ?? string.Empty,
        Text(Property(claim, "status"), "phase") ?? "Unknown"))];

    /// <summary>
    /// Maps the jobs of a job list.
    /// </summary>
    /// <param name="list">The JSON of the list.</param>
    /// <returns>The jobs.</returns>
    internal static IReadOnlyList<JobInfo> Jobs(JsonElement list) => [.. Items(list).Select(Job)];

    /// <summary>
    /// Maps a CronJob.
    /// </summary>
    /// <param name="cronJob">The JSON of the CronJob.</param>
    /// <returns>The CronJob.</returns>
    internal static CronJobInfo CronJob(JsonElement cronJob) => new(
        Text(Property(cronJob, "metadata"), "name") ?? string.Empty,
        Time(Text(Property(cronJob, "metadata"), "creationTimestamp")),
        Time(Text(Property(cronJob, "status"), "lastSuccessfulTime")));

    /// <summary>
    /// Maps a pod.
    /// </summary>
    /// <param name="pod">The JSON of the pod.</param>
    /// <returns>The pod as the watchdog reads it.</returns>
    internal static PodInfo Pod(JsonElement pod)
    {
        var metadata = Property(pod, "metadata");
        var status = Property(pod, "status");
        var spec = Property(pod, "spec");
        var conditions = Array(status, "conditions");
        var disrupted = conditions.FirstOrDefault(condition => Text(condition, "type") == "DisruptionTarget");
        return new PodInfo(
            Text(metadata, "namespace") ?? string.Empty,
            Text(metadata, "name") ?? string.Empty,
            Text(status, "phase") ?? "Unknown",
            Time(Text(metadata, "creationTimestamp")),
            [.. Array(status, "containerStatuses").Concat(Array(status, "initContainerStatuses")).Select(Container)],
            Text(status, "reason"),
            Time(Text(status, "startTime")),
            conditions.Any(condition => Text(condition, "type") == "Ready" && Text(condition, "status") == "True"),
            Text(status, "podIP"),
            Text(spec, "nodeName"),
            disrupted.ValueKind == JsonValueKind.Object ? Time(Text(disrupted, "lastTransitionTime")) : null,
            [.. Array(spec, "volumes").Select(volume => Text(Property(volume, "persistentVolumeClaim"), "claimName")).OfType<string>()],
            Strings(Property(metadata, "labels")) is { Count: > 0 } labels ? labels : null)
        {
            CpuRequestMillis = Math.Max(
                Array(spec, "containers").Sum(CpuRequest),
                Array(spec, "initContainers").Select(CpuRequest).DefaultIfEmpty(0).Max())
        };
    }

    static long CpuRequest(JsonElement container) =>
        Quantity.CpuMillis(Text(Property(Property(container, "resources"), "requests"), "cpu"));

    static ContainerInfo Container(JsonElement status)
    {
        var state = Property(status, "state");
        var terminated = Property(state, "terminated");
        return new ContainerInfo(
            Text(status, "name") ?? string.Empty,
            Bool(status, "ready"),
            Number(status, "restartCount") is { } restarts ? (int)restarts : 0,
            Text(Property(state, "waiting"), "reason"),
            Time(Text(terminated, "finishedAt")),
            Text(terminated, "message"));
    }

    static NodeInfo Node(JsonElement node)
    {
        var metadata = Property(node, "metadata");
        return new NodeInfo(
            Text(metadata, "name") ?? string.Empty,
            [.. Array(Property(node, "status"), "conditions").Select(condition => new NodeCondition(Text(condition, "type") ?? string.Empty, Text(condition, "status") ?? string.Empty, Text(condition, "reason")))])
        {
            Labels = Strings(Property(metadata, "labels")),
            Created = Time(Text(metadata, "creationTimestamp")),
            Deleting = Text(metadata, "deletionTimestamp") is not null,
            TaintKeys = [.. Array(Property(node, "spec"), "taints").Select(taint => Text(taint, "key")).OfType<string>()],
            AllocatableCpuMillis = Quantity.CpuMillis(Text(Property(Property(node, "status"), "allocatable"), "cpu"))
        };
    }

    static JobInfo Job(JsonElement job)
    {
        var metadata = Property(job, "metadata");
        var status = Property(job, "status");
        var conditions = Array(status, "conditions");
        var failed = conditions.FirstOrDefault(condition => Text(condition, "type") == "Failed" && Text(condition, "status") == "True");
        return new JobInfo(
            Text(metadata, "name") ?? string.Empty,
            Time(Text(metadata, "creationTimestamp")),
            [.. Array(metadata, "ownerReferences").Where(owner => Text(owner, "kind") == "CronJob").Select(owner => Text(owner, "name")).OfType<string>()],
            Time(Text(status, "startTime")),
            conditions.Any(condition => Text(condition, "type") == "Complete" && Text(condition, "status") == "True"),
            failed.ValueKind == JsonValueKind.Object,
            failed.ValueKind == JsonValueKind.Object ? Text(failed, "reason") : null,
            failed.ValueKind == JsonValueKind.Object ? Text(failed, "message") : null);
    }

    static JsonElement[] Items(JsonElement list) => Array(list, "items");

    static JsonElement[] Array(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.Array } items ? [.. items.EnumerateArray()] : [];

    static JsonElement Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;

    static string? Text(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    static bool Bool(JsonElement element, string name) => Property(element, name).ValueKind == JsonValueKind.True;

    static long? Number(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt64(out var number) ? number : null;

    static Dictionary<string, string> Strings(JsonElement element) =>
        element.ValueKind == JsonValueKind.Object
            ? element.EnumerateObject().Where(entry => entry.Value.ValueKind == JsonValueKind.String).ToDictionary(entry => entry.Name, entry => entry.Value.GetString()!, StringComparer.Ordinal)
            : [];

    static DateTimeOffset? Time(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time : null;
}
