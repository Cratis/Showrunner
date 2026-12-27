// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The payload of <see cref="ControlRoomOperations.RevokeGrant"/>.
/// </summary>
/// <param name="GrantId">The grant.</param>
/// <param name="WriteOnly">Whether to revoke only its write capabilities.</param>
public record ControlRoomRevokeGrantRequest(string GrantId, bool WriteOnly);
