// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentAuthority;

public class when_the_request_has_another_key_algorithm_than_the_authority : an_enrollment_authority
{
    ControlRoomIssuance _redeemed;
    ControlRoomIssuance _renewed;

    async Task Because()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=anything", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1).CreateSigningRequest();
        _redeemed = await _enrollment.Redeem("one", "secret", request, CancellationToken.None);

        using var current = ControlRoomCertificateAuthority.IssueClient(_root, Request(), Identity, _now.AddMinutes(-5), _now.AddHours(1));
        _renewed = await _enrollment.Renew(current, request, CancellationToken.None);
    }

    [Fact] void should_refuse_the_redemption_as_not_valid() => _redeemed.Outcome.ShouldEqual(2);
    [Fact] void should_refuse_the_renewal_as_not_valid() => _renewed.Outcome.ShouldEqual(2);
    [Fact] void should_not_spend_the_code() => _enrollments.DidNotReceive().Claim(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
