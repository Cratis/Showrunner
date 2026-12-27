// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;
using k8s.Models;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_that_accepts_only_signed_identity : Specification
{
    SigningKeyState _keys;
    DesiredPerformance _desired;
    V1Container _application;
    V1Container _authProxy;

    void Establish() => _keys = PerformanceSamples.Keys();

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.SignForwardedIdentity = true;
        _desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), _keys);
        _application = Container("crm-app");
        _authProxy = Container("crm-authproxy");
    }

    V1Container Container(string name) => _desired.Deployments.Single(deployment => deployment.Metadata.Name == name).Spec.Template.Spec.Containers.Single();

    static string Value(V1Container container, string name) => container.Env.Single(variable => variable.Name == name).Value;

    [Fact] void should_forward_to_the_application_over_https() => Value(_authProxy, "Cratis__AuthProxy__Services__application__Backend__BaseUrl").ShouldEqual("https://crm-app:8443/");
    [Fact] void should_sign_for_the_audience_the_application_verifies() => Value(_authProxy, "Cratis__AuthProxy__Services__application__ForwardedIdentity__Audience").ShouldEqual(Value(_application, "Cratis__Arc__ForwardedIdentity__Audience"));
    [Fact] void should_sign_with_the_current_key() => Value(_authProxy, "Cratis__AuthProxy__Services__application__ForwardedIdentity__KeyId").ShouldEqual(_keys.ForwardedIdentity!.Current.KeyId);
    [Fact] void should_accept_only_signed_forwarded_identity() => Value(_application, "Cratis__Arc__ForwardedIdentity__Enabled").ShouldEqual("true");
    [Fact] void should_share_the_key_and_the_certificates_of_the_hop() => _desired.Secrets.Count(secret => secret.Metadata.Name == "crm-forwarded-identity").ShouldEqual(1);
    [Fact] void should_keep_the_rehearsal_lock_closed() => Value(_authProxy, "Cratis__AuthProxy__Rehearsals__Selection__Enabled").ShouldEqual("false");
    [Fact] void should_not_allow_rehearsal_switching() => _application.Env.Any(variable => variable.Name == "Cratis__Arc__Switching__AllowRehearsalSwitching" && variable.Value == "true").ShouldBeFalse();
}
#endif
