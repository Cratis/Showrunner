// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// One capability a grant gives.
/// </summary>
public class ControlRoomGrantedCapabilitySpec
{
    /// <summary>Gets or sets the capability.</summary>
    [Description("A capability, or a family of them such as chronicle.*.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the target.</summary>
    [Description("What it may act on, as namespace/name with an optional trailing star. Empty is everything the policy reaches.")]
    public string Target { get; set; } = string.Empty;

    /// <summary>Gets or sets the limits as JSON.</summary>
    [Description("The limits of the capability, as JSON.")]
    public string Limits { get; set; } = string.Empty;
}
