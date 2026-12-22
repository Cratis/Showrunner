// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using System.Security.Claims;

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling.for_CreateEnrollment.when_creating_an_enrollment;

public class by_somebody_who_may_not_operate : a_control_room_command<CreateEnrollment>
{
    protected override ClaimsPrincipal Principal => Operators.Somebody;

    async Task Because() => _result = await _scenario.Execute(new CreateEnrollment(_environment, "Fossekall", null));

    [Fact] void should_not_be_authorized() => _result.IsAuthorized.ShouldBeFalse();
    [Fact] void should_not_record_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
