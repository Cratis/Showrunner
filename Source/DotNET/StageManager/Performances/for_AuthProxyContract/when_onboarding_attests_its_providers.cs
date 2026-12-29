// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_onboarding_attests_its_providers : Specification
{
    const string RequireVerifiedEmail = "Cratis__AuthProxy__Invite__RequireVerifiedEmail";
    const string RecipientEmailEvidence = "Ante__Invitations__Exchange__RequireRecipientEmailEvidence";

    IReadOnlyDictionary<string, string> _attested;
    IReadOnlyDictionary<string, string> _anteForAttested;
    IReadOnlyDictionary<string, string> _bound;
    IReadOnlyDictionary<string, string> _anteForBound;
    IReadOnlyDictionary<string, string> _notAttested;

    void Because()
    {
        var attested = PerformanceSamples.Performance();
        _attested = AuthProxyContract.EnvironmentVariables(attested);
        _anteForAttested = AnteContract.EnvironmentVariables(attested);

        var bound = PerformanceSamples.Performance();
        bound.Spec.Onboarding.RequireRecipientEmail = true;
        _bound = AuthProxyContract.EnvironmentVariables(bound);
        _anteForBound = AnteContract.EnvironmentVariables(bound);

        var notAttested = PerformanceSamples.Performance();
        notAttested.Spec.Onboarding.AttestedProviders = [];
        notAttested.Spec.Onboarding.RequireRecipientEmail = true;
        _notAttested = AuthProxyContract.EnvironmentVariables(notAttested);
    }

    [Fact] void should_not_bind_invitations_to_an_email_by_default() => _attested.ContainsKey(RequireVerifiedEmail).ShouldBeFalse();
    [Fact] void should_tell_ante_not_to_require_recipient_email_evidence_by_default() => _anteForAttested[RecipientEmailEvidence].ShouldEqual("false");
    [Fact] void should_bind_invitations_to_a_verified_email_when_asked() => _bound[RequireVerifiedEmail].ShouldEqual("true");
    [Fact] void should_pair_it_with_antes_recipient_email_evidence() => _anteForBound[RecipientEmailEvidence].ShouldEqual("true");
    [Fact] void should_leave_the_binding_off_without_attested_providers() => _notAttested.ContainsKey(RequireVerifiedEmail).ShouldBeFalse();
}
#endif
