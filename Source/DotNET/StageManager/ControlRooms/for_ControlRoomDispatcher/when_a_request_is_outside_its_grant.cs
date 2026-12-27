// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_a_request_is_outside_its_grant : a_control_room_with_grants
{
    TunnelFrame _noSuchGrant;
    TunnelFrame _anotherGrant;
    TunnelFrame _revoked;
    TunnelFrame _expired;
    TunnelFrame _writeUnderRead;
    TunnelFrame _target;
    TunnelFrame _writeRevokedWriting;
    TunnelFrame _writeRevokedReading;
    TunnelFrame _tightened;
    TunnelFrame _inTheGrant;
    TunnelFrame _repeated;
    TunnelFrame _repeatedAgain;

    byte[] Restart => ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web"));

    byte[] Logs(string pod) => ControlRoomJson.Write(new PodsLogsRequest("shop", pod));

    async Task Because()
    {
        _cluster.GetGrant(Arg.Any<string>(), "g-9", Arg.Any<CancellationToken>()).Returns((ControlRoomGrantResource)null);
        _noSuchGrant = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-9", "a-1"));

        // A proof made for g-2 that reaches the grant g-1 is for another grant.
        _anotherGrant = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-2", "a-2"));

        Hold(Resource(ControlRoomGrantKinds.Revoked));
        _revoked = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-1", "b-1"));

        Hold(Resource(ControlRoomGrantKinds.Active, _now.AddSeconds(-1)));
        _expired = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-1", "c-1"));

        Hold(Resource(ControlRoomGrantKinds.Active, null, new ControlRoomGrantedCapability("pods.logs", "shop/*")));
        _writeUnderRead = await Handle(GrantRequest(ControlRoomOperations.RestartDeployment, "shop/web", Restart, "g-1", "d-1"));
        _target = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "kube-system/dns", ControlRoomJson.Write(new PodsLogsRequest("kube-system", "dns")), "g-1", "d-2"));

        Hold(Resource());
        _grant.Status.WriteRevoked = true;
        _writeRevokedWriting = await Handle(GrantRequest(ControlRoomOperations.RestartDeployment, "shop/web", Restart, "g-1", "e-1"));
        _writeRevokedReading = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-1", "e-2"));

        // The owner tightens the policy after the grant was given.
        Hold(Resource());
        _controlRoom.Spec.Capabilities = [new() { Capability = "pods.logs", Grantable = false }, new() { Capability = "pods.*" }];
        _tightened = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-1", "f-1"));

        Hold(Resource());
        _controlRoom.Spec.Capabilities = [new() { Capability = "pods.*" }, new() { Capability = "k8s.*" }];
        var request = GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", Logs("web-1"), "g-1", "g-1-run");
        _inTheGrant = await Handle(request);
        _repeated = await Handle(request);
        _repeatedAgain = await Handle(request);
    }

    [Fact] void should_refuse_a_grant_the_environment_does_not_hold() => _noSuchGrant.ErrorCode.ShouldEqual(ControlRoomErrors.GrantNotFound);
    [Fact] void should_refuse_a_proof_naming_another_grant() => _anotherGrant.ErrorCode.ShouldEqual(ControlRoomErrors.GrantMismatch);
    [Fact] void should_refuse_a_revoked_grant() => _revoked.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_refuse_an_expired_grant() => _expired.ErrorCode.ShouldEqual(ControlRoomErrors.GrantExpired);
    [Fact] void should_refuse_a_write_under_a_read_only_grant() => _writeUnderRead.ErrorCode.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_refuse_a_target_outside_the_grant() => _target.ErrorCode.ShouldEqual(ControlRoomErrors.TargetNotGranted);
    [Fact] void should_refuse_write_after_it_was_revoked() => _writeRevokedWriting.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_let_reading_go_on_after_write_was_revoked() => _writeRevokedReading.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_apply_a_policy_that_was_tightened_after_the_grant() => _tightened.ErrorCode.ShouldEqual(ControlRoomErrors.NotAllowed);
    [Fact] void should_run_a_request_inside_the_grant() => _inTheGrant.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_refuse_a_proof_that_was_already_run() => _repeated.ErrorCode.ShouldEqual(ControlRoomErrors.Replayed);
    [Fact] void should_keep_refusing_it() => _repeatedAgain.ErrorCode.ShouldEqual(ControlRoomErrors.Replayed);
    [Fact] void should_restart_nothing() => _cluster.DidNotReceive().RestartDeployment(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    [Fact] void should_audit_the_refusals_too() => _cluster.Received().RecordGrantEvent(Arg.Any<ControlRoomGrantResource>(), "Warning", "Request", Arg.Is<string>(_ => _.Contains("refused: " + ControlRoomErrors.TargetNotGranted)), Arg.Any<CancellationToken>());
}
#endif
