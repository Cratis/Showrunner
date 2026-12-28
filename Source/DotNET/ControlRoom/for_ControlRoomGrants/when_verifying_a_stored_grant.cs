// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomGrants;

public class when_verifying_a_stored_grant : a_grant_record
{
    ControlRoomGrantDefinition _good;
    ControlRoomGrantDefinition _forAnotherEnvironment;
    ControlRoomGrantDefinition _signedBySomeoneElse;
    ControlRoomGrantDefinition _tampered;

    void Because()
    {
        var signed = ControlRoomGrants.SignDefinition(Definition(), _certificate);
        _good = ControlRoomGrants.VerifyDefinition(signed, _certificate, "environment");
        _forAnotherEnvironment = ControlRoomGrants.VerifyDefinition(signed, _certificate, "someone-else");
        _signedBySomeoneElse = ControlRoomGrants.VerifyDefinition(signed, _otherCertificate, "environment");
        _tampered = ControlRoomGrants.VerifyDefinition(signed[..^4] + "AAAA", _certificate, "environment");
    }

    [Fact] void should_accept_a_grant_the_control_plane_signed() => _good.Id.ShouldEqual("g-1");
    [Fact] void should_keep_what_it_gives() => _good.Capabilities.Count.ShouldEqual(2);
    [Fact] void should_refuse_a_grant_for_another_environment() => _forAnotherEnvironment.ShouldBeNull();
    [Fact] void should_refuse_a_grant_signed_by_someone_else() => _signedBySomeoneElse.ShouldBeNull();
    [Fact] void should_refuse_a_tampered_grant() => _tampered.ShouldBeNull();
}
#endif
