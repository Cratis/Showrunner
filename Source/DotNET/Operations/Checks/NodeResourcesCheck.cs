// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Showrunner.Operations.Alerts;
using Cratis.Showrunner.Operations.Cluster;
using Cratis.Showrunner.Operations.Pipeline;

namespace Cratis.Showrunner.Operations.Checks;

/// <summary>
/// Warns before a node runs out of room: a disk that is filling up, and CPU that its pods have requested nearly all of. Neither shows as a node condition until
/// it is too late. The kubelet reports <c>DiskPressure</c> only after the node has passed its own threshold, and a pod that cannot be scheduled for lack of requested
/// CPU just waits, with the node itself using a fraction of its CPU. <see cref="NodesCheck"/> reports the condition; this reports the approach.
/// </summary>
/// <param name="reader">The cluster reader.</param>
/// <param name="options">The thresholds.</param>
public sealed class NodeResourcesCheck(IClusterReader reader, NodeResourcesCheckOptions options) : IWatchdogCheck
{
    /// <summary>
    /// The name of the check in configuration.
    /// </summary>
    public const string CheckName = "node-resources";

    static readonly TimeSpan[] _summaryTimeouts = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)];

    /// <inheritdoc/>
    public string Name => CheckName;

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Finding>> Collect(CheckContext context, CancellationToken cancellationToken)
    {
        IReadOnlyList<NodeInfo> nodes;
        IReadOnlyList<PodInfo> pods;
        try
        {
            nodes = await reader.ListNodes(cancellationToken);
            pods = await reader.ListPods(null, null, cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            return [new Finding("node-resources:api", $"could not read nodes and pods: {Redaction.Summarize(error.Message)}; inspect watchdog API access", AlertSeverity.Warning)];
        }

        var findings = new List<Finding>();
        foreach (var node in nodes.Where(node => !node.IsChanging(context.Now)))
        {
            await Disk(node, findings, cancellationToken);
            Cpu(node, pods, findings);
        }

        return findings;
    }

    static string Percent(double value) => value.ToString("F1", CultureInfo.InvariantCulture);

    async Task Disk(NodeInfo node, List<Finding> findings, CancellationToken cancellationToken)
    {
        NodeStats? stats = null;
        string? error = null;
        foreach (var timeout in _summaryTimeouts)
        {
            try
            {
                stats = await reader.GetNodeStats(node.Name, timeout, cancellationToken);
                break;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                error = exception.Message;
            }
        }

        if (stats is null)
        {
            findings.Add(new Finding($"node:{node.Name}:stats", $"could not read the disk usage of node {node.Name}: {Redaction.Summarize(error)}; inspect kubelet health and watchdog access", AlertSeverity.Warning));
            return;
        }

        var (name, used, capacity) = Worst(stats);
        if (capacity <= 0)
        {
            return;
        }

        var percent = used * 100.0 / capacity;
        if (percent > options.DiskWarningPercent)
        {
            findings.Add(new Finding(
                $"node:{node.Name}:disk",
                $"node {node.Name} {name} is {Percent(percent)}% full ({used >> 30}Gi of {capacity >> 30}Gi); the kubelet removes images at 85% and evicts pods under disk pressure, so free space or remove unused images before the next release",
                percent > options.DiskCriticalPercent ? AlertSeverity.Critical : AlertSeverity.Warning));
        }
    }

    static (string Name, long Used, long Capacity) Worst(NodeStats stats)
    {
        var fs = ("root disk", stats.FsUsedBytes, stats.FsCapacityBytes);
        if (stats.ImageFsCapacityBytes <= 0)
        {
            return fs;
        }

        var image = ("image disk", stats.ImageFsUsedBytes, stats.ImageFsCapacityBytes);
        return stats.FsCapacityBytes <= 0 || stats.ImageFsUsedBytes * 1.0 / stats.ImageFsCapacityBytes > stats.FsUsedBytes * 1.0 / stats.FsCapacityBytes ? image : fs;
    }

    void Cpu(NodeInfo node, IReadOnlyList<PodInfo> pods, List<Finding> findings)
    {
        if (node.AllocatableCpuMillis <= 0)
        {
            return;
        }

        var requested = pods
            .Where(pod => pod.NodeName == node.Name && pod.Phase is not ("Succeeded" or "Failed"))
            .Sum(pod => pod.CpuRequestMillis);
        var percent = requested * 100.0 / node.AllocatableCpuMillis;
        if (percent > options.CpuRequestsWarningPercent)
        {
            findings.Add(new Finding(
                $"node:{node.Name}:cpu-requests",
                $"pods on node {node.Name} request {Percent(percent)}% of its CPU ({requested}m of {node.AllocatableCpuMillis}m); a release starts new pods beside the old ones and they wait when there is no room, so lower a request, add a node or move a workload",
                AlertSeverity.Warning));
        }
    }
}
