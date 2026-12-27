// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Where the plane reads and records what it knows about grants, apart from the commands that a person gives.
/// </summary>
public interface IControlRoomGrantLedger
{
    /// <summary>
    /// Finds a grant.
    /// </summary>
    /// <param name="grantId">The id of the grant.</param>
    /// <returns>The grant, or null when the plane holds none by that id.</returns>
    Task<ControlRoomGrantView?> Find(string grantId);

    /// <summary>
    /// Lists the grants of an environment that are active.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The grants.</returns>
    Task<IReadOnlyList<ControlRoomGrantView>> ActiveFor(string environment);

    /// <summary>
    /// Records an event on a grant.
    /// </summary>
    /// <param name="grantId">The id of the grant.</param>
    /// <param name="event">The event.</param>
    /// <returns>Awaitable task.</returns>
    Task Append(string grantId, object @event);
}
