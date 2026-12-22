// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling.for_CreateEnrollment.when_creating_an_enrollment;

public class for_an_enrolled_environment : a_control_room_command<CreateEnrollment>
{
    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new CreateEnrollment(_environment, "Fossekall", null));

    [Fact] void should_refuse_it() => _result.ShouldHaveValidationErrors();
    [Fact] void should_not_record_another_enrollment() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
