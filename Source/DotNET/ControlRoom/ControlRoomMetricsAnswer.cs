// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What the pods use. It is a bounded, named read, not a query language: nothing a caller sends changes what is read.
/// </summary>
/// <param name="At">When it was read.</param>
/// <param name="Available">Whether the cluster has a metrics API. A cluster without one answers with no pods.</param>
/// <param name="Truncated">Whether there were more pods than <see cref="MetricsRequest.MaximumPods"/>.</param>
/// <param name="Pods">The pods, heaviest by CPU first.</param>
public record ControlRoomMetricsAnswer(DateTimeOffset At, bool Available, bool Truncated, IReadOnlyList<ControlRoomPodUsage> Pods);

/// <summary>
/// What one pod uses.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The name of the pod.</param>
/// <param name="CpuMillis">The CPU in use, in millicores.</param>
/// <param name="MemoryBytes">The memory in use.</param>
public record ControlRoomPodUsage(string Namespace, string Name, long CpuMillis, long MemoryBytes);
