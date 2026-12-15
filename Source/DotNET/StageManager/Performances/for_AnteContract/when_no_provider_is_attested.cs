// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AnteContract;

public class when_no_provider_is_attested : Specification
{
    IReadOnlyDictionary<string, string> _variables;

    void Because()
    {
        var performance = PerformanceSamples.Performance();
        performance.Spec.Onboarding.AttestedProviders = [];
        _variables = AnteContract.EnvironmentVariables(performance);
    }

    [Fact] void should_ask_for_the_legacy_exchange() => _variables["Ante__Invitations__Exchange__Mode"].ShouldEqual("Legacy");
    [Fact] void should_trust_no_attestation_issuer() => _variables.ContainsKey("Ante__Invitations__Exchange__Attestation__Issuer").ShouldBeFalse();
}
#endif
