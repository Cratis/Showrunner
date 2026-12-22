// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating.for_RestartWorkload.when_restarting_a_workload;

public class an_environment_that_restarts_it : a_control_room_command<RestartWorkload>
{
    ControlRoomRequest _request;

    void Establish()
    {
        Given(Created, Redeemed);
        _sessions.Send(_environment, Arg.Do<ControlRoomRequest>(request => _request = request), Arg.Any<CancellationToken>())
            .Returns(new ControlRoomAnswer(true, string.Empty, default));
    }

    async Task Because() => _result = await _scenario.Execute(new RestartWorkload(_environment, "keldakraft", "core"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_ask_for_a_restart() => _request.Operation.ShouldEqual(ControlRoomOperations.RestartDeployment);
    [Fact] void should_name_the_deployment_as_the_target_of_the_grant() => _request.Target.ShouldEqual("keldakraft/core");
    [Fact] void should_act_for_the_person() => _request.Subject.ShouldEqual("an-operator");
    [Fact] async Task should_record_that_it_restarted() => await _scenario.ShouldHaveAppendedEvent<RestartWorkload, ControlRoomWorkloadRestartRequested>(_environment, _ => _.Succeeded);
}
#endif
