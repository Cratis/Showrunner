// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.Stagedoor.given;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorClient;

public class when_enrolling : a_component
{
    EnrollmentOutcome _outcome;
    StoredIdentity _identity;
    EnrollmentOutcome _again;

    async Task Because()
    {
        var code = await _authority.CreateEnrollment(_environment, StagedoorRole.StageManager, "operator");
        _outcome = await _client.Enroll(code.Format());
        _identity = (await _identities.Load())!;
        _again = await _client.Enroll(code.Format());
    }

    [Fact] void should_enroll() => _outcome.ShouldEqual(EnrollmentOutcome.Enrolled);
    [Fact] void should_keep_an_identity_with_its_own_key() => _identity.Certificate.HasPrivateKey.ShouldBeTrue();
    [Fact] void should_keep_the_role_of_the_code() => _identity.Role.ShouldEqual("stage-manager");
    [Fact] void should_be_admitted_by_the_verifier() => _verifier.Verify(_identity.Certificate).Result.Admitted.ShouldBeTrue();
    [Fact] void should_refuse_the_same_code_a_second_time() => _again.ShouldEqual(EnrollmentOutcome.Refused);
}
#endif
