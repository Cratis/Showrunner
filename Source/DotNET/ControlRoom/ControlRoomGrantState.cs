// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A change in the state of a grant, which an environment reports up the tunnel (<see cref="TunnelFrameKind.GrantState"/>) so that the control plane mirrors it.
/// </summary>
/// <param name="GrantId">The grant.</param>
/// <param name="State">One of <see cref="ControlRoomGrantKinds.Active"/>, <see cref="ControlRoomGrantKinds.Revoked"/> and <see cref="ControlRoomGrantKinds.Expired"/>.</param>
/// <param name="WriteRevoked">Whether only the write capabilities were revoked.</param>
/// <param name="By">What caused it: <c>plane</c>, <c>environment</c> (a kubectl delete), <c>holder</c> or <c>expiry</c>.</param>
/// <param name="LastUsed">When a request last ran under the grant.</param>
/// <param name="Definition">The grant, as the environment holds it. Absent in a report that the grant is gone.</param>
public record ControlRoomGrantState(string GrantId, string State, bool WriteRevoked, string By, DateTimeOffset? LastUsed, ControlRoomGrantDefinition? Definition);
