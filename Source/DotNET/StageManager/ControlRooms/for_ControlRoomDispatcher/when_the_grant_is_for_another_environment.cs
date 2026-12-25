// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_grant_is_for_another_environment : a_control_room_dispatcher
{
    TunnelFrame _answer;

    async Task Because()
    {
        var payload = ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web"));
        var request = new TunnelFrame
        {
            Kind = TunnelFrameKind.Request,
            RequestId = "r-1",
            Operation = ControlRoomOperations.RestartDeployment,
            Payload = payload,
            Grant = ControlRoomGrants.Sign(new("person", "r-1", ControlRoomOperations.RestartDeployment, "shop/web", _now.AddMinutes(1), "warehouse", ControlRoomGrants.Digest(payload)), _controlPlane)
        };
        _answer = await _dispatcher.Handle(_controlRoom, request, _controlPlane, "1.0", "shop", CancellationToken.None);
    }

    [Fact] void should_refuse_it_for_having_no_grant() => _answer.ErrorCode.ShouldEqual(ControlRoomErrors.NoGrant);
    [Fact] void should_restart_nothing() => _cluster.DidNotReceive().RestartDeployment(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
