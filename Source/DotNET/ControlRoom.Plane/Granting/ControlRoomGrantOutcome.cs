// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// What came of a command that changes a grant.
/// </summary>
/// <param name="Succeeded">Whether the environment did it.</param>
/// <param name="ErrorCode">The stable code of the refusal, one of <see cref="ControlRoomErrors"/>, or <c>not-connected</c> and <c>timeout</c>. Empty when it succeeded.</param>
/// <param name="GrantId">The id of the grant.</param>
public record ControlRoomGrantOutcome(bool Succeeded, string ErrorCode, string GrantId);
