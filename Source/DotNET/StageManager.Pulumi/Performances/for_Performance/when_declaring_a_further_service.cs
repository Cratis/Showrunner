// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorPerformance = Cratis.Showrunner.StageManager.Performances.Performance;
using OperatorPerformanceSpec = Cratis.Showrunner.StageManager.Performances.PerformanceSpec;
using OperatorSpecValidator = Cratis.Showrunner.StageManager.Performances.SpecValidator;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances.for_Performance;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_a_further_service : Specification
{
    OperatorPerformanceSpec _spec;

    async Task Because()
    {
        var declared = await DeclaredResources.Run(() => _ = new Performance(
            "keldakraft-identity-origin",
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
                    Services =
                    [
                        new AuthProxyServiceArgs
                        {
                            Name = "identitytoken",
                            PathPrefix = "/connect/token",
                            Url = "http://identity.example.svc.cluster.local/",
                            AnonymousPaths = ["/connect/token"],
                            Tenantless = true,
                        },
                    ],
                    Upstream = new AuthProxyUpstreamArgs { Url = "http://upstream.example.svc.cluster.local/" },
                },
                Ingress = new IngressArgs { ClassName = "nginx", Hosts = ["app.example.com"], TlsIssuerName = "letsencrypt-prod" },
            }));
        _spec = declared.SpecOf<OperatorPerformanceSpec>("Performance");
    }

    [Fact] void should_declare_the_service() => _spec.AuthProxy.Services.Single().Name.ShouldEqual("identitytoken");
    [Fact] void should_declare_the_prefix() => _spec.AuthProxy.Services.Single().PathPrefix.ShouldEqual("/connect/token");
    [Fact] void should_declare_the_address() => _spec.AuthProxy.Services.Single().Url.ShouldEqual("http://identity.example.svc.cluster.local/");
    [Fact] void should_declare_the_anonymous_path() => _spec.AuthProxy.Services.Single().AnonymousPaths.Single().ShouldEqual("/connect/token");
    [Fact] void should_declare_it_tenantless() => _spec.AuthProxy.Services.Single().Tenantless.ShouldBeTrue();
    [Fact] void should_be_a_spec_the_operator_accepts() => OperatorSpecValidator.Validate(new OperatorPerformance { Metadata = new() { Name = "keldakraft-identity-origin", NamespaceProperty = PulumiSpecs.Namespace }, Spec = _spec }).ShouldBeEmpty();
}
#endif
