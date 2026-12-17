// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_the_proxy_signs_its_calls_to_identity : Specification
{
    const string Authority = "Cratis__AuthProxy__Services__application__RoleAuthorities__0__ForwardedIdentity__";
    const string Tenants = "Cratis__AuthProxy__TenantResolutions__0__Options__ForwardedIdentity__";

    IReadOnlyDictionary<string, string> _variables;
    IReadOnlyDictionary<string, ResolvedSecretRef> _secrets;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.RoleAuthorities =
        [
            new()
            {
                Name = "identity",
                Url = "https://identity.example.com/.cratis/access/6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10/me",
                ForwardedIdentity = new() { KeyId = "proxy-roles", Audience = "identity", Secret = new() { Name = "identity-roles-key" } }
            }
        ];
        performance.Spec.AuthProxy.Tenancy = new()
        {
            TenantsEndpoint = "https://identity.example.com/.cratis/access/6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10/tenants",
            ForwardedIdentity = new() { KeyId = "proxy-tenants", Audience = "identity", Secret = new() { Name = "identity-tenants-key", Key = "key" } }
        };
        _variables = AuthProxyContract.EnvironmentVariables(performance);
        _secrets = AuthProxyContract.SigningSecretVariables(performance);
    }

    [Fact] void should_give_the_key_id_of_the_authority() => _variables[$"{Authority}KeyId"].ShouldEqual("proxy-roles");
    [Fact] void should_give_the_audience_of_the_authority() => _variables[$"{Authority}Audience"].ShouldEqual("identity");
    [Fact] void should_give_the_key_id_of_the_tenant_endpoint() => _variables[$"{Tenants}KeyId"].ShouldEqual("proxy-tenants");
    [Fact] void should_never_put_a_key_in_the_variables() => _variables.Keys.Any(key => key.EndsWith("SecretBase64", StringComparison.Ordinal)).ShouldBeFalse();
    [Fact] void should_read_the_key_of_the_authority_from_its_secret() => _secrets[$"{Authority}SecretBase64"].ShouldEqual(new ResolvedSecretRef("identity-roles-key", "secret"));
    [Fact] void should_read_the_key_of_the_tenant_endpoint_from_the_key_named() => _secrets[$"{Tenants}SecretBase64"].ShouldEqual(new ResolvedSecretRef("identity-tenants-key", "key"));
}
#endif
