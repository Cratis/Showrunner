// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// An environment redeemed an enrollment code, once.
/// </summary>
/// <param name="EnrollmentId">The enrollment that was spent.</param>
[EventType]
public record ControlRoomEnrollmentRedeemed(string EnrollmentId);
