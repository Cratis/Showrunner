// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling.for_CreateEnrollment.when_creating_an_enrollment;

public class for_a_new_environment : a_control_room_command<CreateEnrollment>
{
    async Task Because() => _result = await _scenario.Execute(new CreateEnrollment(_environment, "Fossekall", "cfe1.kernel"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] async Task should_record_the_enrollment() => await _scenario.ShouldHaveAppendedEvent<CreateEnrollment, ControlRoomEnrollmentCreated>(_environment);
}
#endif
