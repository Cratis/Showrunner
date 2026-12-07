// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorPerformance = Cratis.Showrunner.StageManager.Performances.Performance;
using OperatorPerformanceSpec = Cratis.Showrunner.StageManager.Performances.PerformanceSpec;
using OperatorSpecValidator = Cratis.Showrunner.StageManager.Performances.SpecValidator;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances.for_Performance;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_a_bearer_route : Specification
{
    OperatorPerformanceSpec _spec;

    async Task Because()
    {
        var declared = await DeclaredResources.Run(() => _ = new Performance(
            "keldakraft-assistants",
            new PerformanceArgs
            {
                Namespace = PulumiSpecs.Namespace,
                AuthProxy = new AuthProxyArgs
                {
                    Providers =
                    [
                        new AuthProxyProviderArgs
                        {
                            Kind = AuthProxyProviderKind.GitHub,
                            Identity = "GitHub",
                            CredentialsSecretName = "assistants-github",
                        },
                    ],
                    Tenancy = new AuthProxyTenancyArgs { TenantId = "Default" },
                    BearerRoutes =
                    [
                        new BearerRouteArgs
                        {
                            PathPrefix = "/mcp",
                            Issuer = "https://identity.example.com/",
                            Audiences = ["example-mcp"],
                            TenantClaimType = "tid",
                            AcceptWithoutIdentityVerification = true,
                            ResourceMetadataUrl = "https://app.example.com/.well-known/oauth-protected-resource/mcp",
                            OrganizationsEndpoint = "/api/internal/organizations",
                        },
                    ],
                    Upstream = new AuthProxyUpstreamArgs { Url = "http://upstream.example.svc.cluster.local/" },
                },
                Ingress = new IngressArgs { ClassName = "nginx", Hosts = ["app.example.com"], TlsIssuerName = "letsencrypt-prod" },
            }));
        _spec = declared.SpecOf<OperatorPerformanceSpec>("Performance");
    }

    [Fact] void should_declare_the_route() => _spec.AuthProxy.BearerRoutes.Single().PathPrefix.ShouldEqual("/mcp");
    [Fact] void should_declare_the_issuer() => _spec.AuthProxy.BearerRoutes.Single().Issuer.ShouldEqual("https://identity.example.com/");
    [Fact] void should_declare_the_audience() => _spec.AuthProxy.BearerRoutes.Single().Audiences.Single().ShouldEqual("example-mcp");
    [Fact] void should_declare_the_tenant_claim() => _spec.AuthProxy.BearerRoutes.Single().TenantClaimType.ShouldEqual("tid");
    [Fact] void should_accept_the_issuers_word() => _spec.AuthProxy.BearerRoutes.Single().AcceptWithoutIdentityVerification.ShouldBeTrue();
    [Fact] void should_declare_the_organizations_endpoint() => _spec.AuthProxy.BearerRoutes.Single().OrganizationsEndpoint.ShouldEqual("/api/internal/organizations");
    [Fact] void should_keep_the_default_token_type() => _spec.AuthProxy.BearerRoutes.Single().TokenTypes.Single().ShouldEqual("at+jwt");
}
#endif
