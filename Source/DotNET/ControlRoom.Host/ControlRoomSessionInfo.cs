// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// An environment whose tunnel is open.
/// </summary>
/// <param name="Environment">The id of the environment.</param>
/// <param name="Identity">The identity in its certificate.</param>
/// <param name="Hello">What it said about itself when it opened the tunnel.</param>
/// <param name="ConnectedAt">When it opened the tunnel.</param>
/// <param name="LastSeen">When a frame last arrived from it.</param>
public record ControlRoomSessionInfo(string Environment, string Identity, ControlRoomHello Hello, DateTimeOffset ConnectedAt, DateTimeOffset LastSeen)
{
    /// <summary>
    /// Gets the summary of the open findings the last heartbeat carried, or <see langword="null"/> when no heartbeat has carried one.
    /// </summary>
    public ControlRoomDigest? Digest { get; init; }

    /// <summary>
    /// Gets what the environment said before it closed the tunnel on purpose, or <see langword="null"/> when it has not.
    /// </summary>
    public ControlRoomGoodbye? Goodbye { get; init; }

    /// <summary>
    /// Gets when the environment said it would be back by, or <see langword="null"/> when it said nothing.
    /// </summary>
    public DateTimeOffset? ExpectedBackBy { get; init; }
}
