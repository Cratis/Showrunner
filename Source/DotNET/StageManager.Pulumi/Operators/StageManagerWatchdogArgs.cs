// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Operators;

/// <summary>
/// The watchdog the operator schedules. It is configuration of the operator, and this is all a deployment says about it: whether it is on, and how often it
/// looks. The operator creates the CronJob, its service account and its rights itself; the deployment wires nothing.
/// </summary>
public sealed class StageManagerWatchdogArgs
{
    /// <summary>
    /// Gets a value indicating whether the operator schedules the watchdog. Defaults to <see langword="true"/>: passing these arguments is asking for it.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Gets how often the watchdog looks: whole minutes up to 59 (<c>5m</c>) or whole hours up to 23 (<c>2h</c>). Defaults to five minutes.
    /// </summary>
    public string Interval { get; init; } = "5m";

    /// <summary>
    /// Gets the checks it runs, or empty for pods, nodes, volumes and certificates. <c>node-resources</c> (a node's disk and requested CPU, before the kubelet reports pressure) and <c>public-urls</c> (which needs <see cref="PublicUrls"/>) can be added.
    /// The operator refuses any other.
    /// </summary>
    public IList<string> Checks { get; init; } = [];

    /// <summary>
    /// Gets the public addresses the <c>public-urls</c> check calls.
    /// </summary>
    public IList<string> PublicUrls { get; init; } = [];

    /// <summary>
    /// Gets the name its findings carry, which says which cluster they are about, or null for the namespace of the operator.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets where its facts are published, or null to run without publishing: the watchdog still runs and leaves its report.
    /// </summary>
    public StageManagerWatchdogReportingArgs? Reporting { get; init; }
}
