// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_request_is_not_to_be_run : a_control_room_dispatcher
{
    TunnelFrame _unknown;
    TunnelFrame _notAllowed;
    TunnelFrame _noGrant;
    TunnelFrame _wrongTarget;
    TunnelFrame _otherNamespace;

    async Task Because()
    {
        _unknown = await Handle(Request("run-anything"));

        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.Status];
        _notAllowed = await Handle(Request(ControlRoomOperations.RestartDeployment, "shop/web", ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web"))));

        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.Status, ControlRoomOperations.RestartDeployment];
        _noGrant = await Handle(Request(ControlRoomOperations.RestartDeployment, "shop/web", ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web")), signed: false));
        _wrongTarget = await Handle(Request(ControlRoomOperations.RestartDeployment, "shop/db", ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web"))));
        _otherNamespace = await Handle(Request(ControlRoomOperations.RestartDeployment, "kube-system/dns", ControlRoomJson.Write(new RestartDeploymentRequest("kube-system", "dns"))));
    }

    [Fact] void should_refuse_an_operation_it_does_not_know() => _unknown.ErrorCode.ShouldEqual(ControlRoomErrors.UnknownOperation);
    [Fact] void should_refuse_an_operation_the_resource_does_not_allow() => _notAllowed.ErrorCode.ShouldEqual(ControlRoomErrors.NotAllowed);
    [Fact] void should_refuse_a_request_without_a_grant() => _noGrant.ErrorCode.ShouldEqual(ControlRoomErrors.NoGrant);
    [Fact] void should_refuse_a_grant_for_another_target() => _wrongTarget.ErrorCode.ShouldEqual(ControlRoomErrors.NoGrant);
    [Fact] void should_refuse_a_namespace_it_may_not_act_in() => _otherNamespace.ErrorCode.ShouldEqual(ControlRoomErrors.NotAllowed);
    [Fact] void should_restart_nothing() => _cluster.DidNotReceive().RestartDeployment(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
