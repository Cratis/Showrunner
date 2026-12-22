// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing.Events;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.given;

public class an_enrollment_ledger : Specification
{
    protected const string EnrollmentId = "fossekall.0123456789abcdef";
    protected const string Secret = "the-secret";

    protected EventStoreForTesting _eventStore;
    protected FixedTime _time;
    protected ControlRoomEnrollmentLedger _ledger;

    void Establish()
    {
        _eventStore = new();
        _time = new();
        _ledger = new(new HostControlRoomEventStores(_eventStore), _time);
    }

    protected Task Enrollment(TimeSpan lifetime) =>
        _eventStore.EventLog.Append(new EventSourceId("fossekall"), new ControlRoomEnrollmentCreated(EnrollmentId, "Fossekall", ControlRoomSecrets.Hash(Secret), _time.GetUtcNow() + lifetime));

    protected Task Append(object @event) => _eventStore.EventLog.Append(new EventSourceId("fossekall"), @event);
}
#endif
