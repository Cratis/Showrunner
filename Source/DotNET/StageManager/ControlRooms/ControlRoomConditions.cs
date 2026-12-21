// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The condition types of a control room.
/// </summary>
public static class ControlRoomConditions
{
    /// <summary>The spec is complete and its values are acceptable.</summary>
    public const string SpecValid = "SpecValid";

    /// <summary>The enrollment is redeemed and the control room holds a valid certificate.</summary>
    public const string Enrolled = "Enrolled";

    /// <summary>The tunnel to the control plane is open.</summary>
    public const string Connected = "Connected";
}
