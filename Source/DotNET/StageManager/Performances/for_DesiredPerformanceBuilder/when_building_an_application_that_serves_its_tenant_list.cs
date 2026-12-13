// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_that_serves_its_tenant_list : Specification
{
    SigningKeyState _keys;
    V1Container _authProxy;

    void Establish() => _keys = PerformanceSamples.Keys();

    void Because()
    {
        var performance = ProxySamples.ConfiguredApplication();
        performance.Spec.Rehearsals.Switching = true;
        _authProxy = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), _keys)
            .Deployments.Single(deployment => deployment.Metadata.Name == "crm-authproxy").Spec.Template.Spec.Containers.Single();
    }

    [Fact] void should_call_the_tenant_list_over_the_signed_hop() => _authProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__TenantResolutions__0__Options__TenantsEndpoint").Value.ShouldEqual("https://crm-app:8443/api/internal/tenants/selectable");
    [Fact] void should_sign_the_tenant_list_with_the_key_of_the_application() => _authProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__TenantResolutions__0__Options__ForwardedIdentity__KeyId").Value.ShouldEqual(_keys.ForwardedIdentity!.Current.KeyId);
    [Fact] void should_take_the_secret_of_the_tenant_list_from_the_shared_secret() => _authProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__TenantResolutions__0__Options__ForwardedIdentity__SecretBase64").ValueFrom.SecretKeyRef.Name.ShouldEqual("crm-forwarded-identity");
}
#endif
