// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentAuthority;

public class when_the_authority_cannot_issue : an_enrollment_authority
{
    ControlRoomIssuance _expired;
    ControlRoomIssuance _notYetValid;
    ControlRoomIssuance _rsa;
    ControlRoomIssuance _withoutKey;

    async Task Because()
    {
        using var expired = ControlRoomCertificateAuthority.CreateAuthority("expired", _now.AddDays(-2), _now.AddDays(-1));
        _expired = await RedeemFrom(expired, Request());
        using var notYetValid = ControlRoomCertificateAuthority.CreateAuthority("not yet valid", _now.AddDays(1), _now.AddDays(2));
        _notYetValid = await RedeemFrom(notYetValid, Request());

        using var withoutKey = X509CertificateLoader.LoadCertificate(_root.RawData);
        _withoutKey = await RedeemFrom(withoutKey, Request());

        using var key = RSA.Create(2048);
        var root = new CertificateRequest("CN=rsa", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        root.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        using var rsa = root.CreateSelfSigned(_now.AddDays(-1), _now.AddDays(1));
        _rsa = await RedeemFrom(rsa, new CertificateRequest("CN=anything", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1).CreateSigningRequest());
    }

    [Fact] void should_refuse_when_the_authority_has_expired() => _expired.Outcome.ShouldEqual(2);
    [Fact] void should_refuse_when_the_authority_is_not_valid_yet() => _notYetValid.Outcome.ShouldEqual(2);
    [Fact] void should_refuse_when_the_authority_does_not_use_ecdsa() => _rsa.Outcome.ShouldEqual(2);
    [Fact] void should_refuse_when_the_authority_has_no_private_key() => _withoutKey.Outcome.ShouldEqual(2);
    [Fact] void should_not_spend_the_code() => _enrollments.DidNotReceive().Claim(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    Task<ControlRoomIssuance> RedeemFrom(X509Certificate2 authority, byte[] request)
    {
        _authority.GetAuthority().Returns(authority);
        return _enrollment.Redeem("one", "secret", request, CancellationToken.None);
    }
}
#endif
