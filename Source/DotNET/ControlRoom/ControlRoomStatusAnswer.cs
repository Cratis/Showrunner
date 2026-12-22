// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The answer to <see cref="ControlRoomOperations.Status"/>: whether the environment is running.
/// </summary>
/// <param name="Version">The version of the operator that answered.</param>
/// <param name="At">When the environment looked.</param>
/// <param name="Workloads">The state of each workload in the namespaces the environment may report on.</param>
public record ControlRoomStatusAnswer(string Version, DateTimeOffset At, IReadOnlyList<ControlRoomWorkload> Workloads);
