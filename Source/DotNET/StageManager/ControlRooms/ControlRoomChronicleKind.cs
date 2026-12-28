// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// What a Chronicle CLI command does.
/// </summary>
public enum ControlRoomChronicleKind
{
    /// <summary>It only reads.</summary>
    Read = 0,

    /// <summary>It changes something.</summary>
    Write = 1,

    /// <summary>It is not a verb known to be safe to allow, or it carries shell syntax.</summary>
    Forbidden = 2
}
