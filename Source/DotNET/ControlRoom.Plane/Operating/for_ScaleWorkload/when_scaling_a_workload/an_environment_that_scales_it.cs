// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating.for_ScaleWorkload.when_scaling_a_workload;

public class an_environment_that_scales_it : a_control_room_command<ScaleWorkload>
{
    ControlRoomRequest _request;

    void Establish()
    {
        Given(Created, Redeemed);
        _sessions.Send(_environment, Arg.Do<ControlRoomRequest>(request => _request = request), Arg.Any<CancellationToken>())
            .Returns(new ControlRoomAnswer(true, string.Empty, default));
    }

    async Task Because() => _result = await _scenario.Execute(new ScaleWorkload(_environment, "keldakraft", "core", 3));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_sign_the_grant_for_the_replicas_too() => _request.Target.ShouldEqual("keldakraft/core@3");
    [Fact] async Task should_record_it_as_a_remedy() => await _scenario.ShouldHaveAppendedEvent<ScaleWorkload, ControlRoomRemedyRequested>(_environment, _ => _.Succeeded && _.Operation == ControlRoomOperations.ScaleDeployment);
}
#endif
