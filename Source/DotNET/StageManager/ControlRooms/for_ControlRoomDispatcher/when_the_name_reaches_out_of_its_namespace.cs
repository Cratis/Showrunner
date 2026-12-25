// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_name_reaches_out_of_its_namespace : a_control_room_dispatcher
{
    const string Name = "../../namespaces/other/deployments/web";
    TunnelFrame _answer;

    async Task Because() => _answer = await Handle(Request(ControlRoomOperations.RestartDeployment, "shop/" + Name, ControlRoomJson.Write(new RestartDeploymentRequest("shop", Name))));

    [Fact] void should_refuse_it_as_not_valid() => _answer.ErrorCode.ShouldEqual(ControlRoomErrors.InvalidRequest);
    [Fact] void should_restart_nothing() => _cluster.DidNotReceive().RestartDeployment(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
