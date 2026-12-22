// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// Says which event store the control plane keeps its facts in when no request is being served: an environment redeeming its code or
/// opening its tunnel has no tenant, so the host names the one place those facts live. The default is the host's own event store; a host with
/// tenants answers with the namespace its operators work in.
/// </summary>
public interface IControlRoomEventStores
{
    /// <summary>
    /// Gets the event store.
    /// </summary>
    /// <returns>The <see cref="IEventStore"/>.</returns>
    ValueTask<IEventStore> Get();
}
