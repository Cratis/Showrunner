// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomGrants;

public class when_verifying_a_grant_for_one_environment : a_signing_certificate
{
    static readonly DateTimeOffset _at = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
    static readonly byte[] _payload = [1, 2, 3];
    ControlRoomGrant _forThisEnvironment;
    ControlRoomGrant _forAnotherEnvironment;
    ControlRoomGrant _forAnotherPayload;
    ControlRoomGrant _withoutAudience;
    ControlRoomGrant _goodForTooLong;

    void Because()
    {
        var signed = ControlRoomGrants.Sign(new("person", "request-1", ControlRoomOperations.ScaleDeployment, "shop/web@3", _at.AddMinutes(2), "shop", ControlRoomGrants.Digest(_payload)), _certificate);
        _forThisEnvironment = Verify(signed, "shop", _payload);
        _forAnotherEnvironment = Verify(signed, "warehouse", _payload);
        _forAnotherPayload = Verify(signed, "shop", [9, 9, 9]);
        _withoutAudience = Verify(ControlRoomGrants.Sign(new("person", "request-1", ControlRoomOperations.ScaleDeployment, "shop/web@3", _at.AddMinutes(2)), _certificate), "shop", _payload);
        _goodForTooLong = Verify(ControlRoomGrants.Sign(new("person", "request-1", ControlRoomOperations.ScaleDeployment, "shop/web@3", _at.AddDays(365), "shop"), _certificate), "shop", _payload);
    }

    ControlRoomGrant Verify(string signed, string audience, byte[] payload) =>
        ControlRoomGrants.Verify(signed, _certificate, "request-1", ControlRoomOperations.ScaleDeployment, "shop/web@3", _at, audience, payload);

    [Fact] void should_accept_it_in_the_environment_it_names() => _forThisEnvironment.ShouldNotBeNull();
    [Fact] void should_refuse_it_in_another_environment() => _forAnotherEnvironment.ShouldBeNull();
    [Fact] void should_refuse_it_for_another_payload() => _forAnotherPayload.ShouldBeNull();
    [Fact] void should_accept_one_from_a_control_plane_that_names_no_audience() => _withoutAudience.ShouldNotBeNull();
    [Fact] void should_refuse_one_that_is_good_for_longer_than_a_request_takes() => _goodForTooLong.ShouldBeNull();
}
#endif
