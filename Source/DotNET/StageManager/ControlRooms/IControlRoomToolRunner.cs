// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Runs the real tools (kubectl, the Chronicle CLI, mongosh) in a tool pod of the environment, with the credentials minted for a grant.
/// </summary>
public interface IControlRoomToolRunner
{
    /// <summary>
    /// Gets a value indicating whether tool pods can be started in this operator. An environment offers only the capabilities it can serve.
    /// </summary>
    bool Available { get; }

    /// <summary>
    /// Starts a session of a tool for a grant.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="grant">The grant, which owns what is minted for the session.</param>
    /// <param name="tool">The tool, one of <see cref="ControlRoomChannelTools"/>.</param>
    /// <param name="open">What was asked for.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The session.</returns>
    Task<IControlRoomToolSession> Start(ControlRoom controlRoom, ControlRoomGrantResource grant, string tool, ControlRoomOpenChannel open, CancellationToken cancellationToken);
}
