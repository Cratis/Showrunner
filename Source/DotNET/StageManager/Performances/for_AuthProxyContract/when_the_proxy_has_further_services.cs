// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_the_proxy_has_further_services : Specification
{
    const string Authorize = "Cratis__AuthProxy__Services__identityauthorize__";
    const string Token = "Cratis__AuthProxy__Services__identitytoken__";

    IReadOnlyDictionary<string, string> _variables;
    IReadOnlyDictionary<string, string> _without;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.Services =
        [
            new() { Name = "identityauthorize", PathPrefix = "/connect/authorize", Url = "http://identity.apps.svc.cluster.local/", Tenantless = true },
            new() { Name = "identitytoken", PathPrefix = "/connect/token", Url = "http://identity.apps.svc.cluster.local/", AnonymousPaths = ["/connect/token", "/connect/token/introspect"], PassCallerAuthorizationPaths = ["/connect/token/introspect"], Tenantless = true }
        ];
        _variables = AuthProxyContract.EnvironmentVariables(performance);
        _without = AuthProxyContract.EnvironmentVariables(PerformanceSamples.Performance(onboarding: false));
    }

    [Fact] void should_cover_the_path_prefix() => _variables[$"{Authorize}PathPrefix"].ShouldEqual("/connect/authorize");
    [Fact] void should_forward_the_backend_to_the_service() => _variables[$"{Authorize}Backend__BaseUrl"].ShouldEqual("http://identity.apps.svc.cluster.local/");
    [Fact] void should_forward_the_frontend_to_the_service() => _variables[$"{Authorize}Frontend__BaseUrl"].ShouldEqual("http://identity.apps.svc.cluster.local/");
    [Fact] void should_keep_a_sign_in_behind_the_session() => _variables.ContainsKey($"{Authorize}AnonymousPaths__0").ShouldBeFalse();
    [Fact] void should_open_the_anonymous_path() => _variables[$"{Token}AnonymousPaths__0"].ShouldEqual("/connect/token");
    [Fact] void should_pass_the_callers_credential_on_only_where_the_service_asks() => (_variables[$"{Token}PassCallerAuthorizationPaths__0"], _variables.ContainsKey($"{Token}PassCallerAuthorizationPaths__1")).ShouldEqual(("/connect/token/introspect", false));
    [Fact] void should_reach_the_service_without_a_tenant() => _variables[$"{Token}Tenantless"].ShouldEqual("true");
    [Fact] void should_keep_the_catch_all_routes_for_the_application() => _variables["Cratis__AuthProxy__Services__application__Default"].ShouldEqual("true");
    [Fact] void should_declare_no_service_by_default() => _without.Keys.Any(key => key.Contains("identity", StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
