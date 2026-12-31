// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_with_tenants_from_a_cratis_identity : Specification
{
    const string Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10";
    const string Tenants = "Cratis__AuthProxy__TenantResolutions__0__";

    Performance _performance;
    SigningKeyState _keys;
    DesiredPerformance _desired;

    V1Container AuthProxy => _desired.Deployments.SelectMany(deployment => deployment.Spec.Template.Spec.Containers).Single(container => container.Name == "authproxy");

    void Establish()
    {
        _performance = PerformanceSamples.Performance();
        _performance.Spec.Identity = new() { Enabled = true, Product = Product };
        _performance.Spec.AuthProxy.Tenancy = new() { FromIdentity = true };
        _keys = SigningKeys.Ensure(null, 0, 2, null, IdentityHosts.For(_performance), PerformanceSamples.Now);
    }

    void Because() => _desired = DesiredPerformanceBuilder.Build(_performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), _keys);

    static string? Value(V1Container container, string name) => container.Env.SingleOrDefault(variable => variable.Name == name)?.Value;

    [Fact] void should_let_the_person_choose_among_the_tenants_the_service_lists() => Value(AuthProxy, $"{Tenants}Strategy").ShouldEqual("Selection");
    [Fact] void should_ask_the_service_over_https_for_the_tenants() => Value(AuthProxy, $"{Tenants}Options__TenantsEndpoint").ShouldEqual($"https://crm-identity:8443/.cratis/access/{Product}/tenants");
    [Fact] void should_sign_the_call_for_the_audience_the_service_verifies() => Value(AuthProxy, $"{Tenants}Options__ForwardedIdentity__Audience").ShouldEqual("crm-identity.apps");
    [Fact] void should_sign_with_the_key_the_service_verifies_with() => AuthProxy.Env.Single(variable => variable.Name == $"{Tenants}Options__ForwardedIdentity__SecretBase64").ValueFrom.SecretKeyRef.Name.ShouldEqual("crm-identity-keys");

    // AuthProxy refuses one signing key for the tenants and the roles: an authority does not borrow trust from tenant selection.
    [Fact] void should_not_sign_the_tenants_with_the_key_of_the_roles() => Value(AuthProxy, $"{Tenants}Options__ForwardedIdentity__KeyId").ShouldNotEqual(Value(AuthProxy, "Cratis__AuthProxy__Services__application__RoleAuthorities__0__ForwardedIdentity__KeyId"));
    [Fact] void should_read_the_tenants_key_from_its_own_secret_key() => AuthProxy.Env.Single(variable => variable.Name == $"{Tenants}Options__ForwardedIdentity__SecretBase64").ValueFrom.SecretKeyRef.Key.ShouldEqual("secret-1");
    [Fact] void should_read_the_role_key_from_the_first_secret_key() => AuthProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__Services__application__RoleAuthorities__0__ForwardedIdentity__SecretBase64").ValueFrom.SecretKeyRef.Key.ShouldEqual("secret-0");
}
#endif
