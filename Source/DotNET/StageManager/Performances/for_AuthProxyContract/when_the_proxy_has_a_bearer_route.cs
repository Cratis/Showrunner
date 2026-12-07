// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_the_proxy_has_a_bearer_route : Specification
{
    const string Prefix = "Cratis__AuthProxy__Services__application__BearerRoutes__0__";

    IReadOnlyDictionary<string, string> _variables;
    IReadOnlyDictionary<string, string> _without;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.BearerRoutes =
        [
            new()
            {
                PathPrefix = "/mcp",
                Issuer = "https://identity.example.com/",
                Audiences = ["example-mcp", "example-other"],
                TenantClaimType = "tid",
                AcceptWithoutIdentityVerification = true,
                ResourceMetadataUrl = "https://app.example.com/.well-known/oauth-protected-resource/mcp",
                OrganizationsEndpoint = "/api/internal/organizations"
            }
        ];
        _variables = AuthProxyContract.EnvironmentVariables(performance);
        _without = AuthProxyContract.EnvironmentVariables(PerformanceSamples.Performance(onboarding: false));
    }

    [Fact] void should_cover_the_path_prefix() => _variables[$"{Prefix}PathPrefix"].ShouldEqual("/mcp");
    [Fact] void should_name_the_issuer() => _variables[$"{Prefix}Issuers__0__Issuer"].ShouldEqual("https://identity.example.com/");
    [Fact] void should_accept_access_tokens_by_default() => _variables[$"{Prefix}Issuers__0__TokenTypes__0"].ShouldEqual("at+jwt");
    [Fact] void should_accept_the_first_audience() => _variables[$"{Prefix}Audiences__0"].ShouldEqual("example-mcp");
    [Fact] void should_accept_the_second_audience() => _variables[$"{Prefix}Audiences__1"].ShouldEqual("example-other");
    [Fact] void should_read_the_tenant_from_the_claim() => _variables[$"{Prefix}TenantClaimType"].ShouldEqual("tid");
    [Fact] void should_accept_the_issuers_word_for_who_the_caller_is() => _variables[$"{Prefix}AcceptWithoutIdentityVerification"].ShouldEqual("true");
    [Fact] void should_point_a_refused_caller_at_the_resource_metadata() => _variables[$"{Prefix}ResourceMetadataUrl"].ShouldEqual("https://app.example.com/.well-known/oauth-protected-resource/mcp");
    [Fact] void should_let_authproxy_choose_the_organization_from_the_endpoint() => _variables[$"{Prefix}Organizations__Endpoint"].ShouldEqual("/api/internal/organizations");
    [Fact] void should_have_no_bearer_route_by_default() => _without.Keys.Any(key => key.Contains("BearerRoutes", StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
