// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_to_scale_a_deployment : a_control_room_dispatcher
{
    TunnelFrame _answer;
    TunnelFrame _tooMany;
    TunnelFrame _otherReplicas;

    void Establish()
    {
        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.ScaleDeployment];
        _cluster.ScaleDeployment(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
    }

    async Task Because()
    {
        _answer = await Handle(Request(ControlRoomOperations.ScaleDeployment, "shop/web@3", ControlRoomJson.Write(new ScaleDeploymentRequest("shop", "web", 3))));
        _tooMany = await Handle(Request(ControlRoomOperations.ScaleDeployment, "shop/web@500", ControlRoomJson.Write(new ScaleDeploymentRequest("shop", "web", 500)), requestId: "r-2"));
        _otherReplicas = await Handle(Request(ControlRoomOperations.ScaleDeployment, "shop/web@3", ControlRoomJson.Write(new ScaleDeploymentRequest("shop", "web", 0)), requestId: "r-3"));
    }

    [Fact] void should_answer() => _answer.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_set_the_replicas() => _cluster.Received(1).ScaleDeployment("shop", "web", 3, Arg.Any<CancellationToken>());
    [Fact] void should_refuse_more_replicas_than_the_maximum() => _tooMany.ErrorCode.ShouldEqual(ControlRoomErrors.InvalidRequest);
    [Fact] void should_refuse_a_grant_that_was_signed_for_another_number_of_replicas() => _otherReplicas.ErrorCode.ShouldEqual(ControlRoomErrors.NoGrant);
}
#endif
