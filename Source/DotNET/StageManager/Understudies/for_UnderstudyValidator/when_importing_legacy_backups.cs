// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyValidator;

public class when_importing_legacy_backups : Specification
{
    static IReadOnlyList<UnderstudyProblem> Validate(string prefix)
    {
        var spec = UnderstudySamples.Spec();
        spec.Storage = new() { Bucket = "backups", CredentialsSecretName = "credentials", Prefix = prefix };
        spec.LegacyImport = new() { Storage = new() { Bucket = "backups", CredentialsSecretName = "credentials" } };
        return UnderstudyValidator.Validate(spec);
    }

    [Fact] void should_refuse_a_shared_bucket_without_a_prefix() => Validate(string.Empty).Select(problem => problem.Reason).ShouldContain("LegacyBucketNeedsPrefix");
    [Fact] void should_accept_a_shared_bucket_with_a_prefix() => Validate("understudy/").ShouldBeEmpty();
}
#endif
