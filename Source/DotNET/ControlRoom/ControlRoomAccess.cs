// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Whether a capability only looks, or changes things.
/// </summary>
public enum ControlRoomAccess
{
    /// <summary>The capability only reads.</summary>
    Read = 0,

    /// <summary>The capability changes something. Only a person may be granted it.</summary>
    Write = 1
}
