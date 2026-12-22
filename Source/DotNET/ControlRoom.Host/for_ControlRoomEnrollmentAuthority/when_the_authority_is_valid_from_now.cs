// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentAuthority;

public class when_the_authority_is_valid_from_now : an_enrollment_authority
{
    X509Certificate2 _new;
    X509Certificate2 _certificate;
    ControlRoomIssuance _issued;

    void Establish()
    {
        _new = ControlRoomCertificateAuthority.CreateAuthority("new", _now, _now.AddDays(30));
        _authority.GetAuthority().Returns(_new);
    }

    async Task Because()
    {
        _issued = await _enrollment.Redeem("one", "secret", Request(), CancellationToken.None);
        _certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(_issued.Certificate));
    }

    [Fact] void should_issue() => _issued.Outcome.ShouldEqual(0);
    [Fact] void should_start_the_certificate_with_the_authority() => _certificate.NotBefore.ShouldEqual(_new.NotBefore);
    [Fact] void should_issue_a_certificate_that_is_valid_now() => ControlRoomChain.ChainsTo(_certificate, _new, _now, ControlRoomChain.ClientAuthentication).ShouldBeTrue();

    void Destroy()
    {
        _certificate?.Dispose();
        _new.Dispose();
    }
}
#endif
