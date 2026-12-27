// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The payload of <see cref="ControlRoomOperations.PodsLogs"/>.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Pod">The pod.</param>
/// <param name="Container">The container, or empty for its only one.</param>
/// <param name="TailLines">How many of the last lines, bounded by <see cref="ControlRoomBounds"/>.</param>
public record PodsLogsRequest(string Namespace, string Pod, string Container = "", int TailLines = 200);
