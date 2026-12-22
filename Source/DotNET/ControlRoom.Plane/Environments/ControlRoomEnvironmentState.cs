// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// Where an environment is in its enrollment.
/// </summary>
public enum ControlRoomEnvironmentState
{
    /// <summary>
    /// A code was made and has not been redeemed.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// The environment redeemed its code and is allowed to connect.
    /// </summary>
    Enrolled = 1,

    /// <summary>
    /// The environment was revoked.
    /// </summary>
    Revoked = 2,
}
