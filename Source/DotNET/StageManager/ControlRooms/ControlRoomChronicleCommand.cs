// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// A Chronicle CLI command, classified.
/// </summary>
/// <param name="Kind">What it does.</param>
/// <param name="Subject">The thing it acts on, such as an observer, or empty.</param>
public record ControlRoomChronicleCommand(ControlRoomChronicleKind Kind, string Subject);
