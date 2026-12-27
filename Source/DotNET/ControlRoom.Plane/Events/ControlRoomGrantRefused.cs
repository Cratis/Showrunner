// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// Someone asked to give a holder access to an environment, and it was refused: by the plane, or by the environment's policy. The event source is the id the grant would have had.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="IssuedBy">An opaque id of the person who asked.</param>
/// <param name="Actor">The agent acting, or empty.</param>
/// <param name="ErrorCode">The stable code of the refusal.</param>
[EventType]
public record ControlRoomGrantRefused(string Environment, string IssuedBy, string Actor, string ErrorCode);
