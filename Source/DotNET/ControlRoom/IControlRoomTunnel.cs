// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The one call an environment makes to its control plane. The environment opens it, so nothing in the environment is reachable from outside;
/// the control plane sends requests down the same stream and the environment answers them.
/// </summary>
[Service("cratis.showrunner.controlroom.Tunnel")]
public interface IControlRoomTunnel
{
    /// <summary>
    /// Opens the tunnel. The caller is identified by its client certificate, which the control plane checks against its certificate authority.
    /// </summary>
    /// <param name="frames">The frames the environment sends: a hello first, then heartbeats and answers.</param>
    /// <param name="context">The <see cref="CallContext"/>.</param>
    /// <returns>The frames the control plane sends: requests and cancellations.</returns>
    IAsyncEnumerable<TunnelFrame> Connect(IAsyncEnumerable<TunnelFrame> frames, CallContext context = default);
}
