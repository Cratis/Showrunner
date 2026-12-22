// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// What the read model is started from, and what the tunnel adds to it when it is read.
/// </summary>
internal static class ControlRoomEnvironmentOverlay
{
    /// <summary>
    /// A new environment as the first event about it finds it.
    /// </summary>
    /// <param name="context">The event context.</param>
    /// <returns>The environment.</returns>
    internal static ControlRoomEnvironment New(EventContext context) =>
        new(context.EventSourceId.Value, string.Empty, ControlRoomEnvironmentState.Pending, null, null, null, string.Empty, null, string.Empty, null, false, null, null, string.Empty);

    /// <summary>
    /// Adds what the tunnel says to an environment.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="sessions">The tunnels that are open.</param>
    /// <returns>The environment, connected or not.</returns>
    internal static ControlRoomEnvironment Connect(ControlRoomEnvironment environment, IControlRoomSessions sessions) =>
        sessions.Get(environment.Id) is { } session
            ? environment with { Connected = true, ConnectedAt = session.ConnectedAt, LastSeen = session.LastSeen, Version = session.Hello.Version }
            : environment;
}
