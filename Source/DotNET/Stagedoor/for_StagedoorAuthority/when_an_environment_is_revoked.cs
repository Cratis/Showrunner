// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.given;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorAuthority;

public class when_an_environment_is_revoked : an_authority
{
    X509Certificate2 _certificate;
    ECDsa _key;
    Admission _before;
    Admission _after;
    Admission _otherEnvironment;
    Refusal _renewal;

    async Task Because()
    {
        var code = await _authority.CreateEnrollment(_environment, StagedoorRole.Kernel, "operator");
        var issued = (await _authority.Redeem(code.EnrollmentId, code.Secret, NewKey(out _key))).Identity!;
        _certificate = X509CertificateLoader.LoadCertificate(issued.Certificate);

        var other = await _authority.CreateEnrollment(Guid.NewGuid(), StagedoorRole.Kernel, "operator");
        var otherIssued = (await _authority.Redeem(other.EnrollmentId, other.Secret, NewKey(out _))).Identity!;

        _before = await _verifier.Verify(_certificate);
        await _authority.Revoke(_environment);
        _after = await _verifier.Verify(_certificate);
        _renewal = (await _authority.Renew(_certificate, _key.ExportSubjectPublicKeyInfo())).Refusal;
        _otherEnvironment = await _verifier.Verify(X509CertificateLoader.LoadCertificate(otherIssued.Certificate));
    }

    [Fact] void should_have_admitted_it_before() => _before.Admitted.ShouldBeTrue();
    [Fact] void should_stop_admitting_it() => _after.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_it_a_renewal() => _renewal.ShouldEqual(Refusal.NotAdmitted);
    [Fact] void should_leave_another_environment_alone() => _otherEnvironment.Admitted.ShouldBeTrue();
}
#endif
