// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing.Events;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.given;

public class a_control_room_authority : Specification
{
    protected EventStoreForTesting _eventStore;
    protected FixedTime _time;
    protected IControlRoomKeyStore _keys;
    protected ControlRoomAuthority _authority;

    protected static ControlRoomPlaneOptions Plane => new() { Endpoint = "https://tunnel.example.com" };

    void Establish()
    {
        _eventStore = new();
        _time = new();
        _keys = new InMemoryKeys();
        _authority = new(_keys, new HostControlRoomEventStores(_eventStore), Options.Create(Plane), _time);
    }

    void Destroy() => _authority.Dispose();

    protected Task Append(object @event) => _eventStore.EventLog.Append(new EventSourceId("fossekall"), @event);

    sealed class InMemoryKeys : IControlRoomKeyStore
    {
        ControlRoomKeys? _kept;

        public Task<ControlRoomKeys?> Load(CancellationToken cancellationToken) => Task.FromResult(_kept);

        public Task<bool> TryCreate(ControlRoomKeys keys, CancellationToken cancellationToken)
        {
            if (_kept is not null)
            {
                return Task.FromResult(false);
            }

            _kept = keys;
            return Task.FromResult(true);
        }
    }
}
#endif
