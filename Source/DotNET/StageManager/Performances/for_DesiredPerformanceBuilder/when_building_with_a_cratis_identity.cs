// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_with_a_cratis_identity : Specification
{
    const string Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10";
    const string RoleAuthority = "Cratis__AuthProxy__Services__application__RoleAuthorities__0__";

    Performance _performance;
    SigningKeyState _keys;
    DesiredPerformance _desired;

    V1Container Identity => Container("identity");
    V1Container AuthProxy => Container("authproxy");
    V1Container Ante => Container("ante");

    void Establish()
    {
        _performance = PerformanceSamples.Performance();
        _performance.Spec.Identity = new()
        {
            Enabled = true,
            Product = Product,
            InitialAccess = [new() { Tenant = "cratis", IdentityProvider = "github", Subject = "134365", Role = "Administrator" }]
        };
        _keys = SigningKeys.Ensure(null, 0, 2, null, IdentityHosts.For(_performance), PerformanceSamples.Now);
    }

    void Because() => _desired = DesiredPerformanceBuilder.Build(_performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), _keys);

    V1Container Container(string name) => _desired.Deployments.SelectMany(deployment => deployment.Spec.Template.Spec.Containers).Single(container => container.Name == name);

    static string? Value(V1Container container, string name) => container.Env.SingleOrDefault(variable => variable.Name == name)?.Value;

    static string Reference(V1Container container, string name)
    {
        var reference = container.Env.Single(variable => variable.Name == name).ValueFrom.SecretKeyRef;
        return $"{reference.Name}/{reference.Key}";
    }

    [Fact] void should_run_exactly_one_identity() => _desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-identity").Spec.Replicas.ShouldEqual(1);
    [Fact] void should_run_the_default_identity_image() => Identity.Image.ShouldEqual(IdentitySpec.DefaultImage);
    [Fact] void should_keep_its_service_inside_the_cluster() => _desired.Services.Single(service => service.Metadata.Name == "crm-identity").Spec.Type.ShouldEqual("ClusterIP");
    [Fact] void should_serve_https_on_its_service() => _desired.Services.Single(service => service.Metadata.Name == "crm-identity").Spec.Ports.Any(port => port.Port == IdentityContract.HttpsPort).ShouldBeTrue();
    [Fact] void should_answer_for_the_product() => Value(Identity, "Identity__AccessControl__Products__identity__Product").ShouldEqual(Product);
    [Fact] void should_record_decisions_in_the_store_of_the_application() => Value(Identity, "Identity__AccessControl__Products__identity__EventStore").ShouldEqual(_performance.Spec.Application.EventStores[0]);
    [Fact] void should_give_the_first_access_of_the_product() => Value(Identity, "Identity__AccessControl__Products__identity__InitialAccess__0__Subject").ShouldEqual("134365");
    [Fact] void should_give_it_in_the_tenant() => Value(Identity, "Identity__AccessControl__Products__identity__InitialAccess__0__Tenant").ShouldEqual("cratis");
    [Fact] void should_give_it_the_role() => Value(Identity, "Identity__AccessControl__Products__identity__InitialAccess__0__Role").ShouldEqual("Administrator");
    [Fact] void should_name_the_properties_of_its_events_like_the_products() => Value(Identity, "Identity__Application__EventNaming").ShouldEqual("camelCase");
    [Fact] void should_keep_its_own_work_in_a_store_of_its_own() => Value(Identity, "Identity__Application__EventStore").ShouldEqual("identity-crm");
    [Fact] void should_verify_who_authproxy_says_signed_in() => Value(Identity, "Cratis__Arc__ForwardedIdentity__Enabled").ShouldEqual("true");
    [Fact] void should_verify_with_the_key_authproxy_signs_with() => Value(Identity, "Cratis__Arc__ForwardedIdentity__Keys__0__KeyId").ShouldEqual(_keys.Identity!.Current.KeyId);
    [Fact] void should_take_the_key_from_the_secret_and_never_as_a_value() => Reference(Identity, "Cratis__Arc__ForwardedIdentity__Keys__0__SecretBase64").ShouldEqual("crm-identity-keys/secret-0");
    [Fact] void should_take_the_chronicle_connection_from_its_secret() => Reference(Identity, "Cratis__Chronicle__ConnectionString").ShouldEqual("chronicle-connection/connectionString");
    [Fact] void should_hand_no_key_to_a_container_as_a_value() => _desired.Deployments.SelectMany(deployment => deployment.Spec.Template.Spec.Containers).SelectMany(container => container.Env).Any(variable => variable.Value == _keys.Identity!.Current.SecretBase64).ShouldBeFalse();
    [Fact] void should_reach_the_lobby_of_the_application() => Value(Identity, "Identity__AccessControl__Ante__Lobbies__0__Store").ShouldEqual("ante-crm");
    [Fact] void should_ask_the_lobby_under_the_audience_it_answers_to() => Value(Identity, "Identity__AccessControl__Ante__Lobbies__0__LobbyAudience").ShouldEqual("crm.lobby");
    [Fact] void should_ask_the_lobby_as_itself() => Value(Identity, "Identity__AccessControl__Ante__Lobbies__0__HostAudience").ShouldEqual("crm.identity");
    [Fact] void should_make_the_lobby_listen_to_it_beside_the_application() => Value(Ante, "Ante__HostStores__1").ShouldEqual("identity-crm");
    [Fact] void should_let_the_lobby_grant_the_roles_the_application_declares() => Value(Ante, "Ante__Onboarding__AccessControl__DeclarationStores__0").ShouldEqual(_performance.Spec.Application.EventStores[0]);
    [Fact] void should_make_it_a_role_authority_of_authproxy() => Value(AuthProxy, $"{RoleAuthority}Url").ShouldEqual($"https://crm-identity:8443/.cratis/access/{Product}/me");
    [Fact] void should_sign_the_calls_of_authproxy_for_it() => Value(AuthProxy, $"{RoleAuthority}ForwardedIdentity__Audience").ShouldEqual("crm-identity.apps");
    [Fact] void should_sign_with_the_key_it_verifies_with() => Reference(AuthProxy, $"{RoleAuthority}ForwardedIdentity__SecretBase64").ShouldEqual("crm-identity-keys/secret-0");
    [Fact] void should_make_authproxy_trust_its_certificate() => Value(AuthProxy, "Cratis__AuthProxy__BackendTls__TrustedCertificateAuthoritiesPath").ShouldEqual("/run/secrets/identity/ca.crt");
    [Fact] void should_keep_the_public_roots_trusted_by_authproxy() => System.Text.Encoding.UTF8.GetString(_desired.Secrets.Single(secret => secret.Metadata.Name == "crm-identity-keys").Data["ca.crt"]).Length.ShouldBeGreaterThan(_keys.Identity!.Authority.CertificatePem.Length);
    [Fact] void should_not_mount_its_private_key_into_authproxy() => _desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-authproxy").Spec.Template.Spec.Volumes
        .Where(volume => volume.Projected is not null).SelectMany(volume => volume.Projected.Sources).Where(source => source.Secret.Name == "crm-identity-keys").SelectMany(source => source.Secret.Items).Select(item => item.Key).ShouldContainOnly("ca.crt");
    [Fact] void should_not_keep_the_key_of_the_authority_where_pods_mount_it() => _desired.Secrets.Single(secret => secret.Metadata.Name == "crm-identity-keys").Data.Values.Any(value => System.Text.Encoding.UTF8.GetString(value) == _keys.Identity!.Authority.PrivateKeyPem).ShouldBeFalse();
    [Fact] void should_own_what_it_creates() => _desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-identity").Metadata.OwnerReferences.Single().Name.ShouldEqual("crm");
}
#endif
