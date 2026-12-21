// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_to_restart_a_deployment : a_control_room_dispatcher
{
    TunnelFrame _answer;

    async Task Because() => _answer = await Handle(Request(ControlRoomOperations.RestartDeployment, "shop/web", ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web"))));

    [Fact] void should_answer() => _answer.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_restart_that_deployment() => _cluster.Received(1).RestartDeployment("shop", "web", Arg.Any<CancellationToken>());
}
#endif
