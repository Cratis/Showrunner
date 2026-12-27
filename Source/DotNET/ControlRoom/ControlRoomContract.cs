// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The revision of the tunnel contract: its frames, grants and operations. An environment says its revision when it connects and in <c>describe</c>.
/// An environment that says none is on revision 1.
/// </summary>
public static class ControlRoomContract
{
    /// <summary>The first revision: six typed operations and one signed grant per request.</summary>
    public const int First = 1;

    /// <summary>The revision with grants the environment owns, capabilities, <c>describe</c>, grant lifecycle frames and streaming channels.</summary>
    public const int Revision = 2;
}
