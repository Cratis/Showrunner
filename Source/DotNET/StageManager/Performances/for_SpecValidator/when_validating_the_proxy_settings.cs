// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_SpecValidator;

public class when_validating_the_proxy_settings : Specification
{
    static IReadOnlyList<string> Validate(Action<PerformanceSpec> change)
    {
        var performance = ProxySamples.ConfiguredApplication();
        change(performance.Spec);
        return SpecValidator.Validate(performance);
    }

    [Fact] void should_accept_every_optional_setting() => SpecValidator.Validate(ProxySamples.ConfiguredApplication()).Count.ShouldEqual(0);
    [Fact] void should_refuse_a_tenant_and_an_endpoint_together() => Validate(spec => spec.AuthProxy.Tenancy!.TenantId = "Default").Single().ShouldEqual("authProxy.tenancy takes tenantId or tenantsEndpoint, not both.");
    [Fact] void should_refuse_tenancy_that_names_neither() => Validate(spec => spec.AuthProxy.Tenancy = new()).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_tenants_endpoint_that_is_not_a_url() => Validate(spec => spec.AuthProxy.Tenancy!.TenantsEndpoint = "tenants").Count.ShouldEqual(1);
    [Fact] void should_refuse_signing_with_a_key_id_that_has_a_space() => Validate(spec => spec.AuthProxy.Tenancy!.ForwardedIdentity = new() { KeyId = "a b", Audience = "identity", Secret = new() { Name = "key" } }).Single().ShouldEqual("authProxy.tenancy.forwardedIdentity needs a keyId of 1 to 64 letters, digits, underscores or hyphens.");
    [Fact] void should_refuse_signing_without_a_secret() => Validate(spec => spec.AuthProxy.Tenancy!.ForwardedIdentity = new() { KeyId = "roles", Audience = "identity" }).Single().ShouldEqual("authProxy.tenancy.forwardedIdentity needs the Secret that holds the key.");
    [Fact] void should_accept_signing_that_is_complete() => Validate(spec => spec.AuthProxy.Tenancy!.ForwardedIdentity = new() { KeyId = "roles", Audience = "identity", Secret = new() { Name = "key" } }).Count.ShouldEqual(0);
    [Fact] void should_refuse_a_required_claim_without_a_name() => Validate(spec => spec.AuthProxy.RequiredClaims = [new() { AnyOf = ["acme"] }]).Count.ShouldEqual(1);
    [Fact] void should_refuse_an_empty_value_of_a_required_claim() => Validate(spec => spec.AuthProxy.RequiredClaims = [new() { Claim = "urn:github:team", AnyOf = [" "] }]).Count.ShouldEqual(1);
    [Fact] void should_accept_a_required_claim_that_only_has_to_be_present() => Validate(spec => spec.AuthProxy.RequiredClaims = [new() { Claim = "urn:github:team" }]).Count.ShouldEqual(0);
    [Fact] void should_refuse_pages_without_a_config_map() => Validate(spec => spec.AuthProxy.Pages = new()).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_key_ring_without_a_claim() => Validate(spec => spec.AuthProxy.DataProtection = new()).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_key_ring_with_several_replicas() => Validate(spec =>
    {
        spec.AuthProxy.DataProtection = new() { ClaimName = "keys" };
        spec.AuthProxy.Replicas = 2;
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_scope_with_a_comma() => Validate(spec => spec.AuthProxy.Providers[0].Scopes = ["read:user,user:email"]).Count.ShouldEqual(1);
    [Fact] void should_refuse_credentials_without_a_secret_name() => Validate(spec => spec.AuthProxy.Providers[0].CredentialsSecretRef = new()).Count.ShouldEqual(1);
    [Fact] void should_refuse_an_empty_ingress_annotation_name() => Validate(spec => spec.Ingress.Annotations[" "] = "x").Count.ShouldEqual(1);
    [Fact] void should_accept_a_role_authority() => Validate(spec => spec.AuthProxy.RoleAuthorities = [new() { Name = "identity", Url = "https://identity.example.com/.cratis/access/p/me", IdentityVerification = "BestEffort", Timeout = "00:00:05" }]).Count.ShouldEqual(0);
    [Fact] void should_refuse_a_role_authority_without_a_name() => Validate(spec => spec.AuthProxy.RoleAuthorities = [new() { Url = "https://identity.example.com/me" }]).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_role_authority_without_an_address() => Validate(spec => spec.AuthProxy.RoleAuthorities = [new() { Name = "identity", Url = "me" }]).Count.ShouldEqual(1);
    [Fact] void should_refuse_an_unknown_identity_verification() => Validate(spec => spec.AuthProxy.RoleAuthorities = [new() { Name = "identity", Url = "https://identity.example.com/me", IdentityVerification = "Sometimes" }]).Count.ShouldEqual(1);
    static IReadOnlyList<string> SignedGateway()
    {
        var gateway = ProxySamples.Gateway();
        gateway.Spec.AuthProxy.SignForwardedIdentity = true;
        return SpecValidator.Validate(gateway);
    }

    static AuthProxyService Service() => new() { Name = "identityauthorize", PathPrefix = "/connect/authorize", Url = "http://identity.apps.svc.cluster.local/" };

    [Fact] void should_accept_signing_the_identity_forwarded_to_the_application() => Validate(spec => spec.AuthProxy.SignForwardedIdentity = true).Count.ShouldEqual(0);
    [Fact] void should_refuse_signing_the_identity_forwarded_by_a_gateway() => SignedGateway().Single().StartsWith("authProxy.signForwardedIdentity needs", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_accept_a_path_of_the_application_served_without_a_session() => Validate(spec =>
    {
        spec.AuthProxy.AnonymousPaths = ["/api/webhooks/payments"];
        spec.AuthProxy.PassCallerAuthorizationPaths = ["/api/webhooks/payments"];
    }).Count.ShouldEqual(0);
    [Fact] void should_refuse_serving_the_whole_site_without_a_session() => Validate(spec => spec.AuthProxy.AnonymousPaths = ["/"]).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_path_without_a_session_that_holds_a_dot_segment() => Validate(spec => spec.AuthProxy.AnonymousPaths = ["/api/../mcp"]).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_path_without_a_session_that_authproxy_owns() => Validate(spec => spec.AuthProxy.AnonymousPaths = ["/.cratis/me"]).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_path_without_a_session_that_the_lobby_owns() => Validate(spec => spec.AuthProxy.AnonymousPaths = ["/_invite/exchange"]).Count.ShouldEqual(1);
    [Fact] void should_refuse_passing_the_credential_on_a_path_behind_the_sign_in() => Validate(spec => spec.AuthProxy.PassCallerAuthorizationPaths = ["/api/webhooks/payments"]).Single().ShouldEqual("authProxy.passCallerAuthorizationPaths '/api/webhooks/payments' must be one of authProxy.anonymousPaths.");
    [Fact] void should_refuse_a_service_that_passes_the_credential_on_a_path_behind_the_sign_in() => Validate(spec =>
    {
        var service = Service();
        service.PassCallerAuthorizationPaths = [service.PathPrefix];
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_service_on_the_path_of_the_invitations() => Validate(spec =>
    {
        var service = Service();
        service.PathPrefix = "/_invite";
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_service_named_as_the_one_that_forwards_invitations() => Validate(spec =>
    {
        var service = Service();
        service.Name = "lobbyinvite";
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_accept_a_further_service() => Validate(spec => spec.AuthProxy.Services = [Service()]).Count.ShouldEqual(0);
    [Fact] void should_accept_an_anonymous_path_under_the_prefix() => Validate(spec =>
    {
        var service = Service();
        service.AnonymousPaths = ["/connect/authorize/callback"];
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(0);
    [Fact] void should_refuse_a_service_for_the_whole_site() => Validate(spec =>
    {
        var service = Service();
        service.PathPrefix = "/";
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_service_over_a_path_authproxy_owns() => Validate(spec =>
    {
        var service = Service();
        service.PathPrefix = "/.cratis/me";
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_service_named_like_the_application() => Validate(spec =>
    {
        var service = Service();
        service.Name = "application";
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_an_anonymous_path_outside_the_prefix() => Validate(spec =>
    {
        var service = Service();
        service.AnonymousPaths = ["/connect/token"];
        spec.AuthProxy.Services = [service];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_two_services_on_one_prefix() => Validate(spec =>
    {
        var other = Service();
        other.Name = "other";
        spec.AuthProxy.Services = [Service(), other];
    }).Count.ShouldEqual(1);

    static AuthProxyBearerRoute Route() => new()
    {
        PathPrefix = "/mcp",
        Issuer = "https://identity.example.com/",
        Audiences = ["example-mcp"],
        ResourceMetadataUrl = "https://app.example.com/.well-known/oauth-protected-resource/mcp"
    };

    [Fact] void should_accept_a_bearer_route() => Validate(spec => spec.AuthProxy.BearerRoutes = [Route()]).Count.ShouldEqual(0);
    [Fact] void should_refuse_a_bearer_route_without_a_path() => Validate(spec => spec.AuthProxy.BearerRoutes = [new() { Issuer = "https://i.example.com/", Audiences = ["a"] }]).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_bearer_route_for_the_whole_site() => Validate(spec =>
    {
        var route = Route();
        route.PathPrefix = "/";
        spec.AuthProxy.BearerRoutes = [route];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_bearer_route_with_an_http_issuer() => Validate(spec =>
    {
        var route = Route();
        route.Issuer = "http://identity.example.com/";
        spec.AuthProxy.BearerRoutes = [route];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_bearer_route_without_an_audience() => Validate(spec =>
    {
        var route = Route();
        route.Audiences = [];
        spec.AuthProxy.BearerRoutes = [route];
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_bearer_route_with_a_resource_metadata_url_that_is_not_https() => Validate(spec =>
    {
        var route = Route();
        route.ResourceMetadataUrl = "/.well-known/oauth-protected-resource/mcp";
        spec.AuthProxy.BearerRoutes = [route];
    }).Count.ShouldEqual(1);
    [Theory]
    [InlineData("organizations")]
    [InlineData("//elsewhere.example.com/organizations")]
    [InlineData("https://elsewhere.example.com/organizations")]
    public void should_refuse_an_organizations_endpoint_that_is_not_a_path_on_the_application(string endpoint) => Validate(spec =>
    {
        var route = Route();
        route.OrganizationsEndpoint = endpoint;
        spec.AuthProxy.BearerRoutes = [route];
    }).Count.ShouldEqual(1);

    [Fact] void should_accept_an_organizations_endpoint_that_is_a_path_on_the_application() => Validate(spec =>
    {
        var route = Route();
        route.OrganizationsEndpoint = "/api/internal/organizations";
        spec.AuthProxy.BearerRoutes = [route];
    }).Count.ShouldEqual(0);

    [Fact] void should_refuse_the_same_path_twice() => Validate(spec => spec.AuthProxy.BearerRoutes = [Route(), Route()]).Count.ShouldEqual(1);
}
#endif
