// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// An environment was revoked: its connection is refused and its certificate is not renewed.
/// </summary>
/// <param name="Reason">Why, in words for the people operating.</param>
[EventType]
public record ControlRoomEnvironmentRevoked(string Reason);
