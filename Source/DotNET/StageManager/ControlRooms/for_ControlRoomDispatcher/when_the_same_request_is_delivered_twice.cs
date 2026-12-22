// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_same_request_is_delivered_twice : a_control_room_dispatcher
{
    TunnelFrame _first;
    TunnelFrame _second;

    async Task Because()
    {
        var request = Request(ControlRoomOperations.RestartDeployment, "shop/web", ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web")));
        _first = await Handle(request);
        _second = await Handle(request);
    }

    [Fact] void should_run_it_the_first_time() => _first.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_refuse_the_second_delivery() => _second.ErrorCode.ShouldEqual(ControlRoomErrors.Replayed);
    [Fact] void should_run_it_once() => _cluster.Received(1).RestartDeployment("shop", "web", Arg.Any<CancellationToken>());
}
#endif
