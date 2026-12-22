// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// The host's own event store, the default for <see cref="IControlRoomEventStores"/>.
/// </summary>
/// <param name="eventStore">The host's <see cref="IEventStore"/>.</param>
public class HostControlRoomEventStores(IEventStore eventStore) : IControlRoomEventStores
{
    /// <inheritdoc/>
    public ValueTask<IEventStore> Get() => ValueTask.FromResult(eventStore);
}
