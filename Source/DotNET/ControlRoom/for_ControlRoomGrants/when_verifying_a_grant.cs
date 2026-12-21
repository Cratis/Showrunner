// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomGrants;

public class when_verifying_a_grant : a_signing_certificate
{
    ControlRoomGrant _good;
    ControlRoomGrant _forAnotherRequest;
    ControlRoomGrant _forAnotherOperation;
    ControlRoomGrant _forAnotherTarget;
    ControlRoomGrant _expired;
    ControlRoomGrant _signedBySomeoneElse;
    ControlRoomGrant _tampered;

    void Because()
    {
        var signed = ControlRoomGrants.Sign(Grant(), _certificate);
        _good = ControlRoomGrants.Verify(signed, _certificate, "request-1", ControlRoomOperations.RestartDeployment, "shop/web", _now);
        _forAnotherRequest = ControlRoomGrants.Verify(signed, _certificate, "request-2", ControlRoomOperations.RestartDeployment, "shop/web", _now);
        _forAnotherOperation = ControlRoomGrants.Verify(signed, _certificate, "request-1", ControlRoomOperations.Status, "shop/web", _now);
        _forAnotherTarget = ControlRoomGrants.Verify(signed, _certificate, "request-1", ControlRoomOperations.RestartDeployment, "shop/db", _now);
        _expired = ControlRoomGrants.Verify(signed, _certificate, "request-1", ControlRoomOperations.RestartDeployment, "shop/web", _now.AddMinutes(2));
        _signedBySomeoneElse = ControlRoomGrants.Verify(signed, _otherCertificate, "request-1", ControlRoomOperations.RestartDeployment, "shop/web", _now);
        _tampered = ControlRoomGrants.Verify(signed[..^4] + "AAAA", _certificate, "request-1", ControlRoomOperations.RestartDeployment, "shop/web", _now);
    }

    [Fact] void should_accept_it_for_exactly_the_request_it_was_signed_for() => _good.Subject.ShouldEqual("person");
    [Fact] void should_refuse_it_for_another_request() => _forAnotherRequest.ShouldBeNull();
    [Fact] void should_refuse_it_for_another_operation() => _forAnotherOperation.ShouldBeNull();
    [Fact] void should_refuse_it_for_another_target() => _forAnotherTarget.ShouldBeNull();
    [Fact] void should_refuse_it_when_it_has_expired() => _expired.ShouldBeNull();
    [Fact] void should_refuse_it_when_someone_else_signed_it() => _signedBySomeoneElse.ShouldBeNull();
    [Fact] void should_refuse_it_when_it_was_changed() => _tampered.ShouldBeNull();
}
#endif
