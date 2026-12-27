// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A grant as an environment holds it: what the plane signed, and what has happened to it since.
/// </summary>
/// <param name="Definition">The grant as it was signed.</param>
/// <param name="State">One of <see cref="ControlRoomGrantKinds.Active"/>, <see cref="ControlRoomGrantKinds.Revoked"/> and <see cref="ControlRoomGrantKinds.Expired"/>.</param>
/// <param name="WriteRevoked">Whether the write capabilities were revoked while the grant stays active for reading.</param>
/// <param name="LastUsed">When a request last ran under it, or null.</param>
public record ControlRoomGrantRecord(ControlRoomGrantDefinition Definition, string State, bool WriteRevoked = false, DateTimeOffset? LastUsed = null);
