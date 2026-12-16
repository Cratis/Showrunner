// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_the_proxy_has_a_role_authority : Specification
{
    const string Prefix = "Cratis__AuthProxy__Services__application__RoleAuthorities__0__";

    IReadOnlyDictionary<string, string> _variables;
    IReadOnlyDictionary<string, string> _without;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.RoleAuthorities =
        [
            new()
            {
                Name = "identity",
                Url = "https://identity.example.com/.cratis/access/6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10/me",
                IdentityVerification = "BestEffort",
                Timeout = "00:00:05"
            }
        ];
        _variables = AuthProxyContract.EnvironmentVariables(performance);
        _without = AuthProxyContract.EnvironmentVariables(PerformanceSamples.Performance(onboarding: false));
    }

    [Fact] void should_name_the_authority() => _variables[$"{Prefix}Name"].ShouldEqual("identity");
    [Fact] void should_give_its_address() => _variables[$"{Prefix}Url"].ShouldEqual("https://identity.example.com/.cratis/access/6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10/me");
    [Fact] void should_give_how_it_verifies() => _variables[$"{Prefix}IdentityVerification"].ShouldEqual("BestEffort");
    [Fact] void should_give_how_long_to_wait() => _variables[$"{Prefix}Timeout"].ShouldEqual("00:00:05");
    [Fact] void should_have_no_role_authority_by_default() => _without.Keys.Any(key => key.Contains("RoleAuthorities", StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
