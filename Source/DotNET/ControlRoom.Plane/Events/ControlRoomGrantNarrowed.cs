// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// What a grant gives was reduced to a part of what it gave.
/// </summary>
/// <param name="Capabilities">What it gives now.</param>
/// <param name="By">An opaque id of the person who did it.</param>
[EventType]
public record ControlRoomGrantNarrowed(IEnumerable<ControlRoomGrantedCapability> Capabilities, string By);
