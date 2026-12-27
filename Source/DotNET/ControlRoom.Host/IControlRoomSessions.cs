// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// The tunnels that are open to the control plane right now, and the way to send a request down one.
/// </summary>
public interface IControlRoomSessions
{
    /// <summary>
    /// Raised when an environment opens its tunnel.
    /// </summary>
    event Action<ControlRoomSessionInfo> Connected;

    /// <summary>
    /// Raised when an environment's tunnel closes.
    /// </summary>
    event Action<ControlRoomSessionInfo> Disconnected;

    /// <summary>
    /// Raised when an environment reports that a grant changed state. The first argument is the id of the environment.
    /// </summary>
    event Action<string, ControlRoomGrantState> GrantStateReported;

    /// <summary>
    /// Raised when an environment reports every grant it holds, which it does when its tunnel opens. A grant the plane holds for it that is not in the set is gone.
    /// </summary>
    event Action<string, ControlRoomGrantSet> GrantsReported;

    /// <summary>
    /// Gets the environments whose tunnel is open.
    /// </summary>
    /// <returns>The sessions.</returns>
    IReadOnlyList<ControlRoomSessionInfo> GetConnected();

    /// <summary>
    /// Gets the session of one environment.
    /// </summary>
    /// <param name="environment">The id of the environment.</param>
    /// <returns>The session, or null when its tunnel is not open.</returns>
    ControlRoomSessionInfo? Get(string environment);

    /// <summary>
    /// Closes the connection of an environment, for example when it is revoked. It may connect again only if it is still allowed to.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns><see langword="true"/> when it was connected.</returns>
    bool Disconnect(string environment);

    /// <summary>
    /// Sends a request down the tunnel of an environment and waits for the answer. The request carries a grant signed for exactly this request.
    /// </summary>
    /// <param name="environment">The id of the environment.</param>
    /// <param name="request">The <see cref="ControlRoomRequest"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>. Cancelling tells the environment to stop.</param>
    /// <returns>The <see cref="ControlRoomAnswer"/>.</returns>
    Task<ControlRoomAnswer> Send(string environment, ControlRoomRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Asks an environment to open an interactive channel to a tool, under a grant.
    /// </summary>
    /// <param name="environment">The id of the environment.</param>
    /// <param name="request">The <see cref="ControlRoomChannelRequest"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomChannelOpening"/>.</returns>
    Task<ControlRoomChannelOpening> OpenChannel(string environment, ControlRoomChannelRequest request, CancellationToken cancellationToken);
}
