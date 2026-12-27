// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using Cratis.Showrunner.ControlRoom.Plane.Authority;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// The <see cref="IControlRoomGrantLedger"/> that keeps its facts in the event store of the control plane.
/// </summary>
/// <param name="eventStores">The <see cref="IControlRoomEventStores"/>.</param>
public class ChronicleControlRoomGrantLedger(IControlRoomEventStores eventStores) : IControlRoomGrantLedger
{
    static readonly TimeSpan _wait = TimeSpan.FromSeconds(10);

    /// <inheritdoc/>
    public async Task<ControlRoomGrantView?> Find(string grantId)
    {
        var eventStore = await eventStores.Get();
        return await eventStore.ReadModels.GetInstanceById<ControlRoomGrantView>(grantId);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ControlRoomGrantView>> ActiveFor(string environment)
    {
        var eventStore = await eventStores.Get();
        var grants = await eventStore.ReadModels.Observe<ControlRoomGrantView>(_ => _.Environment == environment && _.State == ControlRoomGrantKinds.Active).Timeout(_wait).FirstAsync();
        return [.. grants];
    }

    /// <inheritdoc/>
    public async Task Append(string grantId, object @event)
    {
        var eventStore = await eventStores.Get();
        await eventStore.EventLog.Append(new EventSourceId(grantId), @event);
    }
}
