// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.Codes;
using Cratis.Showrunner.Stagedoor.given;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorAuthority;

public class when_an_enrollment_is_redeemed : an_authority
{
    EnrollmentCode _code;
    Issuance _issuance;
    Admission _admission;
    ECDsa _key;

    async Task Because()
    {
        _code = await _authority.CreateEnrollment(_environment, StagedoorRole.Kernel, "operator");
        _issuance = await _authority.Redeem(_code.EnrollmentId, _code.Secret, NewKey(out _key));
        using var certificate = X509CertificateLoader.LoadCertificate(_issuance.Identity!.Certificate);
        _admission = await _verifier.Verify(certificate);
    }

    [Fact] void should_issue_an_identity() => _issuance.Identity.ShouldNotBeNull();
    [Fact] void should_admit_the_certificate() => _admission.Admitted.ShouldBeTrue();
    [Fact] void should_name_the_environment_by_its_guid() => _admission.Identity!.Value.Environment.ShouldEqual(_environment);
    [Fact] void should_name_the_role() => _admission.Identity!.Value.Role.ShouldEqual("kernel");
    [Fact] void should_name_the_trust_domain() => _admission.Identity!.Value.TrustDomain.ShouldEqual("cratis.test");
    [Fact] void should_carry_the_fingerprint_of_the_root_in_the_code() => _code.RootFingerprint.ShouldEqual(StagedoorAuthority.FingerprintOf(_issuance.Identity!.Root));
    [Fact] void should_not_keep_the_secret_itself() => _store.ListEnrollments(_environment).Result.Single().SecretHash.ShouldNotContain(_code.Secret);
    [Fact] void should_issue_a_short_lived_certificate() => (_issuance.Identity!.NotAfter - _issuance.Identity.NotBefore).ShouldBeLessThan(TimeSpan.FromDays(8));
}
#endif
