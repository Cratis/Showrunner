// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// How far the control room's part of a pasted bundle is trusted, decided before anything is spent.
/// </summary>
enum ControlRoomPartTrust
{
    /// <summary>The bundle has no control room.</summary>
    None = 0,

    /// <summary>The part cannot be read as a code.</summary>
    Malformed = 1,

    /// <summary>The part points somewhere other than the address that was set or typed, or disagrees with what the bundle says about it.</summary>
    Refused = 2,

    /// <summary>The link is pinned to a host, no tunnel address is set, and the part points to another host.</summary>
    NotAtATrustedAddress = 3,

    /// <summary>Nothing is set that the part could be held to.</summary>
    Unpinned = 4,

    /// <summary>The part points to the address this product is set to trust.</summary>
    Pinned = 5
}
