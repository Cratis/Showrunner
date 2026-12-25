// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_to_delete_evicted_pods : a_control_room_dispatcher
{
    TunnelFrame _answer;
    TunnelFrame _elsewhere;

    void Establish()
    {
        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.DeleteEvictedPods];
        _cluster.DeleteEvictedPods("shop", Arg.Any<CancellationToken>()).Returns(24);
    }

    async Task Because()
    {
        _answer = await Handle(Request(ControlRoomOperations.DeleteEvictedPods, "shop", ControlRoomJson.Write(new DeleteEvictedPodsRequest("shop"))));
        _elsewhere = await Handle(Request(ControlRoomOperations.DeleteEvictedPods, "kube-system", ControlRoomJson.Write(new DeleteEvictedPodsRequest("kube-system")), requestId: "r-2"));
    }

    [Fact] void should_answer_with_how_many_were_deleted() => System.Text.Encoding.UTF8.GetString(_answer.Payload).ShouldContain("24");
    [Fact] void should_not_touch_a_namespace_the_control_room_may_not_act_in() => _elsewhere.ErrorCode.ShouldEqual(ControlRoomErrors.NotAllowed);
    [Fact] void should_delete_only_in_the_namespace_that_was_asked() => _cluster.DidNotReceive().DeleteEvictedPods("kube-system", Arg.Any<CancellationToken>());
}
#endif
