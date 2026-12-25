// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Operations.Checks;

/// <summary>
/// The options of <see cref="NodeResourcesCheck"/>.
/// </summary>
public sealed record NodeResourcesCheckOptions
{
    /// <summary>
    /// Gets the percentage of a node's disk above which a warning is raised. The kubelet starts to remove images at 85% and evicts pods under disk pressure, so this is the room to act in.
    /// </summary>
    public int DiskWarningPercent { get; init; } = 80;

    /// <summary>
    /// Gets the percentage of a node's disk above which the finding is critical.
    /// </summary>
    public int DiskCriticalPercent { get; init; } = 90;

    /// <summary>
    /// Gets the percentage of a node's allocatable CPU that its pods request above which a warning is raised. A release starts new pods beside the old ones, so a node this full has no room for it.
    /// </summary>
    public int CpuRequestsWarningPercent { get; init; } = 90;
}
