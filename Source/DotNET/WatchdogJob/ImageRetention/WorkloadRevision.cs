// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// One revision of a workload: a ReplicaSet of a Deployment, with the images its pods run.
/// </summary>
/// <param name="Number">The revision number the Deployment controller gave it. The highest is the current one.</param>
/// <param name="Images">The images of its containers and init containers, as written in the pod template.</param>
public sealed record WorkloadRevision(long Number, IReadOnlyList<string> Images);
