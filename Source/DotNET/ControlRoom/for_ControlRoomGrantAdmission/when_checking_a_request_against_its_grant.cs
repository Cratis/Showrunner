// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomGrantAdmission;

public class when_checking_a_request_against_its_grant : a_grant_record
{
    ControlRoomGrantDecision _allowed;
    ControlRoomGrantDecision _unknown;
    ControlRoomGrantDecision _anotherGrant;
    ControlRoomGrantDecision _revoked;
    ControlRoomGrantDecision _expiredByState;
    ControlRoomGrantDecision _expiredByTime;
    ControlRoomGrantDecision _writeUnderReadOnly;
    ControlRoomGrantDecision _outsideTarget;
    ControlRoomGrantDecision _writeRevokedForRead;
    ControlRoomGrantDecision _writeRevokedForWrite;
    ControlRoomGrantDecision _lastsWithTheHolder;

    void Because()
    {
        _allowed = ControlRoomGrantAdmission.Check(Record(), Proof(), "pods.logs", "shop/web", _now);
        _unknown = ControlRoomGrantAdmission.Check(null, Proof(), "pods.logs", "shop/web", _now);
        _anotherGrant = ControlRoomGrantAdmission.Check(Record(), Proof("g-2"), "pods.logs", "shop/web", _now);
        _revoked = ControlRoomGrantAdmission.Check(Record(ControlRoomGrantKinds.Revoked), Proof(), "pods.logs", "shop/web", _now);
        _expiredByState = ControlRoomGrantAdmission.Check(Record(ControlRoomGrantKinds.Expired), Proof(), "pods.logs", "shop/web", _now);
        _expiredByTime = ControlRoomGrantAdmission.Check(Record(notAfter: _now.AddSeconds(-1)), Proof(), "pods.logs", "shop/web", _now);
        _writeUnderReadOnly = ControlRoomGrantAdmission.Check(Record(capabilities: new ControlRoomGrantedCapability("pods.logs", "shop/*")), Proof(), "k8s.restart", "shop/web", _now);
        _outsideTarget = ControlRoomGrantAdmission.Check(Record(), Proof(), "pods.logs", "other/web", _now);
        _writeRevokedForRead = ControlRoomGrantAdmission.Check(Record(writeRevoked: true), Proof(), "pods.logs", "shop/web", _now);
        _writeRevokedForWrite = ControlRoomGrantAdmission.Check(Record(writeRevoked: true), Proof(), "k8s.restart", "shop/web", _now);
        _lastsWithTheHolder = ControlRoomGrantAdmission.Check(Record(), Proof(), "pods.logs", "shop/web", _now.AddDays(30));
    }

    [Fact] void should_allow_a_request_inside_the_grant() => _allowed.Allowed.ShouldBeTrue();
    [Fact] void should_say_which_part_of_the_grant_allowed_it() => _allowed.Granted.Name.ShouldEqual("pods.logs");
    [Fact] void should_refuse_a_grant_it_does_not_hold() => _unknown.ErrorCode.ShouldEqual(ControlRoomErrors.GrantNotFound);
    [Fact] void should_refuse_a_proof_naming_another_grant() => _anotherGrant.ErrorCode.ShouldEqual(ControlRoomErrors.GrantMismatch);
    [Fact] void should_refuse_a_revoked_grant() => _revoked.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_refuse_a_grant_that_expired() => _expiredByState.ErrorCode.ShouldEqual(ControlRoomErrors.GrantExpired);
    [Fact] void should_refuse_a_grant_past_its_end() => _expiredByTime.ErrorCode.ShouldEqual(ControlRoomErrors.GrantExpired);
    [Fact] void should_refuse_a_write_under_a_read_only_grant() => _writeUnderReadOnly.ErrorCode.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_refuse_a_target_outside_the_grant() => _outsideTarget.ErrorCode.ShouldEqual(ControlRoomErrors.TargetNotGranted);
    [Fact] void should_let_reading_go_on_when_only_write_was_revoked() => _writeRevokedForRead.Allowed.ShouldBeTrue();
    [Fact] void should_refuse_writing_when_write_was_revoked() => _writeRevokedForWrite.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_not_cap_a_grant_that_lasts_with_its_holder() => _lastsWithTheHolder.Allowed.ShouldBeTrue();
}
#endif
