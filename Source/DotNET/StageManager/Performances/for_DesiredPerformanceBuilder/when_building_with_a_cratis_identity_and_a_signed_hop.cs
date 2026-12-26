// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_with_a_cratis_identity_and_a_signed_hop : Specification
{
    Performance _performance;
    SigningKeyState _keys;
    DesiredPerformance _desired;

    V1Container AuthProxy => _desired.Deployments.SelectMany(deployment => deployment.Spec.Template.Spec.Containers).Single(container => container.Name == "authproxy");

    void Establish()
    {
        _performance = PerformanceSamples.Performance();
        _performance.Spec.Rehearsals = new() { Selection = true };
        _performance.Spec.Identity = new() { Enabled = true, Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10" };
        _keys = SigningKeys.Ensure(null, 0, 2, BackendHosts.For(_performance), IdentityHosts.For(_performance), PerformanceSamples.Now);
    }

    void Because() => _desired = DesiredPerformanceBuilder.Build(_performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), _keys);

    string Trusted => System.Text.Encoding.UTF8.GetString(_desired.Secrets.Single(secret => secret.Metadata.Name == "crm-forwarded-identity").Data["ca.crt"]);

    [Fact] void should_keep_the_one_file_of_authorities_authproxy_trusts() => AuthProxy.Env.Single(variable => variable.Name == "Cratis__AuthProxy__BackendTls__TrustedCertificateAuthoritiesPath").Value.ShouldEqual("/run/secrets/forwarded-identity/ca.crt");
    [Fact] void should_trust_the_authority_of_the_hop_in_it() => Trusted.Contains(_keys.ForwardedIdentity!.Certificates.Authority.CertificatePem.Trim(), StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_trust_the_authority_of_the_identity_in_it() => Trusted.Contains(_keys.Identity!.Authority.CertificatePem.Trim(), StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_use_keys_of_their_own_for_the_two() => _keys.Identity!.Current.SecretBase64.ShouldNotEqual(_keys.ForwardedIdentity!.Current.SecretBase64);
}
#endif
