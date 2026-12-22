// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane;

/// <summary>
/// Names a host uses to decide who may operate environments.
/// </summary>
public static class ControlRoomPlane
{
    /// <summary>
    /// The authorization policy every control room command and query requires. Register it with the host's own rule, for example
    /// <c>AddArcAuthorizationPolicy</c> or an ASP.NET Core policy; without it, nothing is allowed.
    /// </summary>
    public const string Policy = "Cratis.Showrunner.ControlRoom.Plane";
}
