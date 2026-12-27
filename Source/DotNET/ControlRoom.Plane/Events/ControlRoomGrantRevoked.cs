// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// A grant, or only its write capabilities, was revoked.
/// </summary>
/// <param name="Scope">all, or write.</param>
/// <param name="RevokedBy">plane, environment (its owner deleted it with kubectl), holder (the session or journey ended) or expiry.</param>
/// <param name="Reason">Why.</param>
[EventType]
public record ControlRoomGrantRevoked(string Scope, string RevokedBy, string Reason);
