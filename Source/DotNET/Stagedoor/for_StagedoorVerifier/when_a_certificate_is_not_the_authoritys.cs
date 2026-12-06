// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.given;
using Cratis.Showrunner.Stagedoor.Storage;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorVerifier;

public class when_a_certificate_is_not_the_authoritys : an_authority
{
    Admission _none;
    Admission _foreign;
    Admission _expired;
    Admission _otherDomain;

    async Task Because()
    {
        // Another authority with the same domain and its own root issues a certificate for the same environment.
        var impostorStore = new InMemoryStagedoorStore();
        var impostor = new StagedoorAuthority(impostorStore, new AesGcmRootKeyProtection(RandomNumberGenerator.GetBytes(32)), _time, _options);
        var forged = await impostor.CreateEnrollment(_environment, StagedoorRole.Kernel, "attacker");
        var forgedIdentity = (await impostor.Redeem(forged.EnrollmentId, forged.Secret, NewKey(out _))).Identity!;
        await _authority.GetRootCertificate();

        var real = await _authority.CreateEnrollment(_environment, StagedoorRole.Kernel, "operator");
        var realIdentity = (await _authority.Redeem(real.EnrollmentId, real.Secret, NewKey(out _))).Identity!;

        _none = await _verifier.Verify(null);
        _foreign = await _verifier.Verify(X509CertificateLoader.LoadCertificate(forgedIdentity.Certificate));
        _otherDomain = await new StagedoorVerifier(_store, "another.test", _time).Verify(X509CertificateLoader.LoadCertificate(realIdentity.Certificate));
        _time.Advance(TimeSpan.FromDays(30));
        _expired = await _verifier.Verify(X509CertificateLoader.LoadCertificate(realIdentity.Certificate));
    }

    [Fact] void should_refuse_no_certificate() => _none.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_a_certificate_of_another_root() => _foreign.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_another_trust_domain() => _otherDomain.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_an_expired_certificate() => _expired.Admitted.ShouldBeFalse();
}
#endif
