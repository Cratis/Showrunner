// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// How an environment enforces a capability.
/// </summary>
public enum ControlRoomEnforcement
{
    /// <summary>A typed operation that the environment runs itself.</summary>
    Typed = 0,

    /// <summary>A real tool (kubectl, the Chronicle CLI, mongosh) in a tool pod, with credentials minted from the grant, so the system touched enforces the grant too.</summary>
    ToolPod = 1,

    /// <summary>A stream, such as following logs or an exec, that stays open until it ends or the grant does.</summary>
    Stream = 2,

    /// <summary>The <c>ControlRoomGrant</c> resource itself.</summary>
    GrantResource = 3
}
