// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironment.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironment.when_reduced;

public class an_enrollment_that_was_made : given.an_environment_read_model
{
    ControlRoomEnvironment _environment;

    async Task Because()
    {
        await Happened(new ControlRoomEnrollmentCreated("fossekall.1", "Fossekall", "hash", Start.AddDays(1)));
        _environment = _scenario.Instance!;
    }

    [Fact] void should_be_pending() => _environment.State.ShouldEqual(ControlRoomEnvironmentState.Pending);
    [Fact] void should_carry_the_label() => _environment.Label.ShouldEqual("Fossekall");
    [Fact] void should_be_named_by_its_event_source() => _environment.Id.ShouldEqual("fossekall");
    [Fact] void should_not_be_connected() => _environment.Connected.ShouldBeFalse();
}
#endif
