// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Operators;

/// <summary>
/// The image retention of the nodes: a DaemonSet that keeps the newest versions of the images of every Performance and removes the older ones from the node.
/// It needs the node's container runtime socket, which is as powerful as root on the node, so a deployment asks for it by passing these arguments.
/// </summary>
public sealed class StageManagerImageRetentionArgs
{
    /// <summary>
    /// Gets a value indicating whether the chart installs the image retention. Defaults to <see langword="true"/>: passing these arguments is asking for it.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Gets how many versions of a Performance's images to keep, the current one and the ones before it. Defaults to 2: the current and the previous version.
    /// A Performance can ask for another number with <c>ImageRetention</c> of its arguments.
    /// </summary>
    public int Keep { get; init; } = 2;

    /// <summary>
    /// Gets how often each node is looked at: whole minutes (<c>10m</c>) or whole hours (<c>1h</c>). Defaults to ten minutes.
    /// </summary>
    public string Interval { get; init; } = "10m";

    /// <summary>
    /// Gets a value indicating whether it only logs what it would remove. Turn it on first to see the plan.
    /// </summary>
    public bool DryRun { get; init; }

    /// <summary>
    /// Gets the socket of the container runtime on the node, or null for containerd's <c>/run/containerd/containerd.sock</c>.
    /// </summary>
    public string? RuntimeSocket { get; init; }
}
