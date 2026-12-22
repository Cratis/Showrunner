// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Reactors;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Revoking;

/// <summary>
/// Closes the tunnel of an environment that was revoked, so that revoking takes effect at once and not at the next connection.
/// </summary>
/// <param name="sessions">The tunnels that are open.</param>
/// <param name="authority">The <see cref="IControlRoomAuthority"/>, asked whether the environment is still revoked.</param>
[Reactor(Id)]
public class ControlRoomRevocations(IControlRoomSessions sessions, IControlRoomAuthority authority) : IReactor
{
    /// <summary>
    /// The id of the reactor.
    /// </summary>
    public const string Id = "Cratis.Showrunner.ControlRoom.Plane.Revoking.ControlRoomRevocations";

    /// <summary>
    /// Handles an environment being revoked.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The event context.</param>
    /// <returns>A task.</returns>
    public async Task Revoked(ControlRoomEnvironmentRevoked @event, EventContext context)
    {
        var environment = context.EventSourceId.Value;

        // A revocation that is replayed must not close the tunnel of an environment that was enrolled again afterwards.
        if (await authority.Resolve(environment, CancellationToken.None) is null)
        {
            sessions.Disconnect(environment);
        }
    }
}
