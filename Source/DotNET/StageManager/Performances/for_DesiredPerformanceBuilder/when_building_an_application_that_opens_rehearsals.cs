// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_that_opens_rehearsals : Specification
{
    SigningKeyState _keys;
    DesiredPerformance _desired;
    V1Container _application;
    V1Container _authProxy;
    V1Secret _shared;

    void Establish()
    {
        _keys = PerformanceSamples.Keys();
        _keys = _keys with { ForwardedIdentity = _keys.ForwardedIdentity! with { Previous = [new("k-old", "b2xkLXNlY3JldA==")] } };
    }

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.Rehearsals = new()
        {
            Selection = true,
            Switching = true,
            SelectionSource = new() { Url = "https://direct.example.com/environments/production/rehearsal-selection", Credential = new() { Name = "crm-rehearsal-source" } }
        };
        _desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), _keys);
        _application = Container("crm-app");
        _authProxy = Container("crm-authproxy");
        _shared = _desired.Secrets.Single(secret => secret.Metadata.Name == "crm-forwarded-identity");
    }

    V1Container Container(string name) => _desired.Deployments.Single(deployment => deployment.Metadata.Name == name).Spec.Template.Spec.Containers.Single();

    static string Value(V1Container container, string name) => container.Env.Single(variable => variable.Name == name).Value;

    static V1SecretKeySelector Reference(V1Container container, string name) => container.Env.Single(variable => variable.Name == name).ValueFrom.SecretKeyRef;

    [Fact] void should_forward_to_the_application_over_https() => Value(_authProxy, "Cratis__AuthProxy__Services__application__Backend__BaseUrl").ShouldEqual("https://crm-app:8443/");
    [Fact] void should_sign_for_the_audience_the_application_verifies() => Value(_authProxy, "Cratis__AuthProxy__Services__application__ForwardedIdentity__Audience").ShouldEqual(Value(_application, "Cratis__Arc__ForwardedIdentity__Audience"));
    [Fact] void should_sign_with_the_current_key() => Value(_authProxy, "Cratis__AuthProxy__Services__application__ForwardedIdentity__KeyId").ShouldEqual(_keys.ForwardedIdentity!.Current.KeyId);
    [Fact] void should_give_authproxy_the_secret_from_the_shared_secret() => Reference(_authProxy, "Cratis__AuthProxy__Services__application__ForwardedIdentity__SecretBase64").Key.ShouldEqual("secret-0");
    [Fact] void should_give_authproxy_its_client_certificate() => Value(_authProxy, "Cratis__AuthProxy__BackendTls__ClientCertificate__CertificatePath").ShouldEqual("/run/secrets/forwarded-identity/client.crt");
    [Fact] void should_have_authproxy_trust_the_authority_of_the_performance() => System.Text.Encoding.UTF8.GetString(_shared.Data["ca.crt"]).StartsWith(_keys.ForwardedIdentity!.Certificates.Authority.CertificatePem.TrimEnd(), StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_open_the_operator_lock() => Value(_authProxy, "Cratis__AuthProxy__Rehearsals__Selection__Enabled").ShouldEqual("true");
    [Fact] void should_have_the_application_confirm_selections() => Value(_authProxy, "Cratis__AuthProxy__Rehearsals__Selection__Service").ShouldEqual("application");
    [Fact] void should_poll_the_source() => Value(_authProxy, "Cratis__AuthProxy__Rehearsals__Selection__Source__Url").ShouldEqual("https://direct.example.com/environments/production/rehearsal-selection");
    [Fact] void should_take_the_credential_of_the_source_from_its_secret() => $"{Reference(_authProxy, "Cratis__AuthProxy__Rehearsals__Selection__Source__Credential").Name}/{Reference(_authProxy, "Cratis__AuthProxy__Rehearsals__Selection__Source__Credential").Key}".ShouldEqual("crm-rehearsal-source/credential");
    [Fact] void should_allow_rehearsal_switching_in_the_application() => Value(_application, "Cratis__Arc__Switching__AllowRehearsalSwitching").ShouldEqual("true");
    [Fact] void should_accept_only_signed_forwarded_identity() => Value(_application, "Cratis__Arc__ForwardedIdentity__Enabled").ShouldEqual("true");
    [Fact] void should_accept_the_key_it_replaced_while_pods_roll() => Value(_application, "Cratis__Arc__ForwardedIdentity__Keys__1__KeyId").ShouldEqual("k-old");
    [Fact] void should_give_the_application_the_secret_of_every_key_from_the_shared_secret() => Reference(_application, "Cratis__Arc__ForwardedIdentity__Keys__1__SecretBase64").Key.ShouldEqual("secret-1");
    [Fact] void should_serve_https_on_its_own_port() => Value(_application, "Kestrel__Endpoints__Https__Url").ShouldEqual("https://+:8443");
    [Fact] void should_keep_serving_http_on_the_application_port() => Value(_application, "Kestrel__Endpoints__Http__Url").ShouldEqual("http://+:8080");
    [Fact] void should_hand_no_forwarded_identity_secret_to_a_container_as_a_value() => new[] { _application, _authProxy }.SelectMany(container => container.Env).Any(variable => variable.Value?.Contains(_keys.ForwardedIdentity!.Current.SecretBase64, StringComparison.Ordinal) == true).ShouldBeFalse();
    [Fact] void should_expose_the_https_port_on_the_service() => _desired.Services.Single(service => service.Metadata.Name == "crm-app").Spec.Ports.Single(port => port.Name == "https").Port.ShouldEqual(8443);
}
#endif
