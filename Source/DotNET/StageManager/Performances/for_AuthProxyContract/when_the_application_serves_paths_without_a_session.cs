// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_the_application_serves_paths_without_a_session : Specification
{
    const string Application = "Cratis__AuthProxy__Services__application__";

    IReadOnlyDictionary<string, string> _variables;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.AnonymousPaths = ["/status", "/api/webhooks/payments"];
        performance.Spec.AuthProxy.PassCallerAuthorizationPaths = ["/api/webhooks/payments"];
        _variables = AuthProxyContract.EnvironmentVariables(performance);
    }

    [Fact] void should_open_the_first_path_on_the_application() => _variables[$"{Application}AnonymousPaths__0"].ShouldEqual("/status");
    [Fact] void should_open_the_second_path_on_the_application() => _variables[$"{Application}AnonymousPaths__1"].ShouldEqual("/api/webhooks/payments");
    [Fact] void should_pass_the_callers_credential_on_where_the_application_asks() => _variables[$"{Application}PassCallerAuthorizationPaths__0"].ShouldEqual("/api/webhooks/payments");
    [Fact] void should_pass_the_callers_credential_on_nowhere_else() => _variables.ContainsKey($"{Application}PassCallerAuthorizationPaths__1").ShouldBeFalse();
    [Fact] void should_refuse_a_path_that_is_not_as_it_was_sent() => _variables["Cratis__AuthProxy__RequireCanonicalAnonymousPaths"].ShouldEqual("true");
}
#endif
