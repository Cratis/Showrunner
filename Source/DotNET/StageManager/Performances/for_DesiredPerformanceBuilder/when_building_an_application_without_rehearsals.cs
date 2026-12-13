// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_without_rehearsals : Specification
{
    DesiredPerformance _desired;
    V1Container _application;
    V1Container _authProxy;

    void Because()
    {
        var performance = ProxySamples.ConfiguredApplication();
        _desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), SigningKeys.Ensure(null, 0, 2, null, PerformanceSamples.Now));
        _application = Container("crm-app");
        _authProxy = Container("crm-authproxy");
    }

    V1Container Container(string name) => _desired.Deployments.Single(deployment => deployment.Metadata.Name == name).Spec.Template.Spec.Containers.Single();

    static bool Has(V1Container container, string prefix) => container.Env.Any(variable => variable.Name.StartsWith(prefix, StringComparison.Ordinal));

    [Fact] void should_create_no_forwarded_identity_secret() => _desired.Secrets.Any(secret => secret.Metadata.Name == "crm-forwarded-identity").ShouldBeFalse();
    [Fact] void should_forward_to_the_application_over_plain_http_on_its_port() => _authProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__Services__application__Backend__BaseUrl").Value.ShouldEqual("http://crm-app:8080/");
    [Fact] void should_call_the_tenant_list_on_the_address_it_was_given() => _authProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__TenantResolutions__0__Options__TenantsEndpoint").Value.ShouldEqual("http://crm-app/api/internal/tenants/selectable");
    [Fact] void should_not_sign_forwarded_identity() => Has(_authProxy, "Cratis__AuthProxy__Services__application__ForwardedIdentity__").ShouldBeFalse();
    [Fact] void should_not_sign_the_tenant_list() => Has(_authProxy, "Cratis__AuthProxy__TenantResolutions__0__Options__ForwardedIdentity__").ShouldBeFalse();
    [Fact] void should_not_give_authproxy_a_client_certificate() => Has(_authProxy, "Cratis__AuthProxy__BackendTls__").ShouldBeFalse();
    [Fact] void should_not_configure_rehearsals_in_authproxy() => Has(_authProxy, "Cratis__AuthProxy__Rehearsals__").ShouldBeFalse();
    [Fact] void should_not_configure_forwarded_identity_in_the_application() => Has(_application, "Cratis__Arc__ForwardedIdentity__").ShouldBeFalse();
    [Fact] void should_not_trust_forwarded_identity_headers_in_the_application() => Has(_application, "Cratis__Arc__TrustForwardedIdentityHeaders").ShouldBeFalse();
    [Fact] void should_not_configure_rehearsal_switching_in_the_application() => Has(_application, "Cratis__Arc__Switching__").ShouldBeFalse();
    [Fact] void should_not_override_the_kestrel_endpoints_of_the_application() => Has(_application, "Kestrel__").ShouldBeFalse();
    [Fact] void should_not_mount_the_certificates_of_a_signed_hop() => _desired.Deployments.SelectMany(deployment => deployment.Spec.Template.Spec.Volumes).Any(volume => volume.Name == "forwarded-identity").ShouldBeFalse();
    [Fact] void should_expose_only_the_http_port_of_the_application() => _desired.Services.Single(service => service.Metadata.Name == "crm-app").Spec.Ports.Select(port => port.Name).ShouldContainOnly(["http"]);
}
#endif
