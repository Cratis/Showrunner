// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating.for_RestartWorkload.when_restarting_a_workload;

public class an_environment_that_is_not_connected : a_control_room_command<RestartWorkload>
{
    void Establish()
    {
        Given(Created, Redeemed);
        _sessions.Send(_environment, Arg.Any<ControlRoomRequest>(), Arg.Any<CancellationToken>()).Returns(ControlRoomAnswer.NotConnected);
    }

    async Task Because() => _result = await _scenario.Execute(new RestartWorkload(_environment, "keldakraft", "core"));

    [Fact] async Task should_record_that_it_did_not_happen_and_why() =>
        await _scenario.ShouldHaveAppendedEvent<RestartWorkload, ControlRoomWorkloadRestartRequested>(_environment, _ => !_.Succeeded && _.ErrorCode == "not-connected");
}
#endif
