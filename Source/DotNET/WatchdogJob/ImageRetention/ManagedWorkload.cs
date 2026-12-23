// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// A Deployment the operator renders for a Performance, with its history.
/// </summary>
/// <param name="Name">The namespace and name, for the log.</param>
/// <param name="Keep">How many versions to keep, from the Performance, or <see langword="null"/> to use the default of the cluster.</param>
/// <param name="Revisions">Its ReplicaSets, in any order.</param>
public sealed record ManagedWorkload(string Name, int? Keep, IReadOnlyList<WorkloadRevision> Revisions);
