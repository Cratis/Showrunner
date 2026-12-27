// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// The end of a grant was moved later.
/// </summary>
/// <param name="NotAfter">The new end.</param>
/// <param name="By">An opaque id of the person who did it.</param>
[EventType]
public record ControlRoomGrantExtended(DateTimeOffset NotAfter, string By);
