// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What checking a request against its stored grant came to.
/// </summary>
/// <param name="ErrorCode">The stable error code of the refusal, one of <see cref="ControlRoomErrors"/>, or empty when the request is allowed.</param>
/// <param name="Granted">The part of the grant that allows the request, or null when it is refused.</param>
public record ControlRoomGrantDecision(string ErrorCode, ControlRoomGrantedCapability? Granted = null)
{
    /// <summary>
    /// Gets a value indicating whether the request is allowed.
    /// </summary>
    public bool Allowed => ErrorCode.Length == 0;
}
