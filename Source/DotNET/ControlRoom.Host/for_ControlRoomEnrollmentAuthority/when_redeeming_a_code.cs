// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentAuthority;

public class when_redeeming_a_code : an_enrollment_authority
{
    ControlRoomIssuance _issued;
    ControlRoomIssuance _wrongSecret;
    ControlRoomIssuance _badRequest;
    X509Certificate2 _certificate;

    async Task Because()
    {
        _issued = await _enrollment.Redeem("one", "secret", Request(), CancellationToken.None);
        _certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(_issued.Certificate));
        _wrongSecret = await _enrollment.Redeem("one", "wrong", Request(), CancellationToken.None);
        _badRequest = await _enrollment.Redeem("one", "secret", [1, 2, 3], CancellationToken.None);
    }

    [Fact] void should_issue() => _issued.Outcome.ShouldEqual(0);
    [Fact] void should_issue_for_the_identity_of_the_enrollment() => ControlRoomChain.GetIdentity(_certificate).ShouldEqual(Identity);
    [Fact] void should_issue_a_certificate_that_chains_to_the_authority() => ControlRoomChain.ChainsTo(_certificate, _root, _now, ControlRoomChain.ClientAuthentication).ShouldBeTrue();
    [Fact] void should_tell_where_the_control_plane_is() => _issued.Endpoint.ShouldEqual("https://direct.example.com");
    [Fact] void should_record_what_it_issued() => _enrollments.Received(1).Issued(Identity, _certificate.SerialNumber, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    [Fact] void should_refuse_a_code_that_cannot_be_spent() => _wrongSecret.Outcome.ShouldEqual(1);
    [Fact] void should_refuse_a_request_that_is_not_valid() => _badRequest.Outcome.ShouldEqual(2);
    [Fact] void should_not_spend_the_code_on_a_request_that_is_not_valid() => _enrollments.Received(2).Claim(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
