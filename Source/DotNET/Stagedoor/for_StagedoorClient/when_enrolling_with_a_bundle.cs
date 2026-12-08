// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.Stagedoor.given;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorClient;

public class when_enrolling_with_a_bundle : a_component
{
    EnrollmentOutcome _outcome;
    StoredIdentity _identity;

    async Task Because()
    {
        var bundle = await _authority.CreateBundle(_environment, [StagedoorRole.StageManager], "operator");
        _outcome = await _client.Enroll(bundle.Format());
        _identity = (await _identities.Load())!;
    }

    [Fact] void should_enroll() => _outcome.ShouldEqual(EnrollmentOutcome.Enrolled);
    [Fact] void should_keep_the_role_of_the_code() => _identity.Role.ShouldEqual("stage-manager");
}
#endif
