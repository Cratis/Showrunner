// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentAuthority;

public class when_renewing_a_certificate : an_enrollment_authority
{
    ControlRoomIssuance _renewed;
    ControlRoomIssuance _withoutCertificate;
    ControlRoomIssuance _revoked;
    ControlRoomIssuance _foreign;

    async Task Because()
    {
        var first = await _enrollment.Redeem("one", "secret", Request(), CancellationToken.None);
        using var current = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(first.Certificate));
        _renewed = await _enrollment.Renew(current, Request(), CancellationToken.None);
        _withoutCertificate = await _enrollment.Renew(null, Request(), CancellationToken.None);

        using var other = ControlRoomCertificateAuthority.CreateAuthority("other", _now.AddDays(-1), _now.AddDays(30));
        using var foreign = ControlRoomCertificateAuthority.IssueClient(other, Request(), Identity, _now.AddMinutes(-5), _now.AddHours(1));
        _foreign = await _enrollment.Renew(foreign, Request(), CancellationToken.None);

        _authority.Resolve(Identity, Arg.Any<CancellationToken>()).Returns((string)null);
        _revoked = await _enrollment.Renew(current, Request(), CancellationToken.None);
    }

    [Fact] void should_issue_again_for_the_same_identity() => (_renewed.Outcome == 0 && _renewed.Identity == Identity).ShouldBeTrue();
    [Fact] void should_refuse_without_a_certificate() => _withoutCertificate.Outcome.ShouldEqual(1);
    [Fact] void should_refuse_a_certificate_from_another_authority() => _foreign.Outcome.ShouldEqual(1);
    [Fact] void should_refuse_a_revoked_enrollment() => _revoked.Outcome.ShouldEqual(1);
}
#endif
