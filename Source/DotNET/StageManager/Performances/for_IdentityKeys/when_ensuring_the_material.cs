// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.StageManager.Performances.for_IdentityKeys;

public class when_ensuring_the_material : Specification
{
    static readonly string[] _hosts = ["crm-identity", "crm-identity.apps.svc"];

    IdentityMaterial _first;
    IdentityMaterial _again;
    IdentityMaterial _rotated;
    IdentityMaterial _nearExpiry;
    IdentityMaterial _renamed;

    void Because()
    {
        _first = IdentityKeys.Ensure(null, 0, false, 2, _hosts, "apps/crm identity authority", PerformanceSamples.Now);
        _again = IdentityKeys.Ensure(_first, 0, false, 2, _hosts, "apps/crm identity authority", PerformanceSamples.Now.AddDays(1));
        _rotated = IdentityKeys.Ensure(_first, 1, true, 2, _hosts, "apps/crm identity authority", PerformanceSamples.Now.AddDays(1));
        _nearExpiry = IdentityKeys.Ensure(_first, 0, false, 2, _hosts, "apps/crm identity authority", PerformanceSamples.Now + ForwardedIdentityKeys.CertificateLifetime - TimeSpan.FromDays(1));
        _renamed = IdentityKeys.Ensure(_first, 0, false, 2, ["shop-identity"], "apps/crm identity authority", PerformanceSamples.Now.AddDays(1));
    }

    static X509Certificate2 Certificate(CertificateMaterial material) => X509Certificate2.CreateFromPem(material.CertificatePem);

    static bool IssuedBy(CertificateMaterial certificate, CertificateMaterial authority)
    {
        using var leaf = Certificate(certificate);
        using var root = Certificate(authority);
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = leaf.NotBefore.AddMinutes(10);
        return chain.Build(leaf);
    }

    [Fact] void should_issue_the_certificate_from_its_own_authority() => IssuedBy(_first.Server, _first.Authority).ShouldBeTrue();
    [Fact] void should_name_the_service_in_the_certificate()
    {
        using var certificate = Certificate(_first.Server);
        certificate.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single().EnumerateDnsNames().ShouldContainOnly(_hosts);
    }

    [Fact] void should_make_a_key_of_thirty_two_bytes() => Convert.FromBase64String(_first.Current.SecretBase64).Length.ShouldEqual(32);
    [Fact] void should_keep_everything_when_nothing_changed() => _again.ShouldEqual(_first with { Previous = _again.Previous, PreviousAuthorities = _again.PreviousAuthorities });
    [Fact] void should_replace_the_key_when_the_rotation_is_raised() => _rotated.Current.KeyId.ShouldNotEqual(_first.Current.KeyId);
    [Fact] void should_keep_verifying_the_replaced_key() => _rotated.Previous.First().ShouldEqual(_first.Current);
    [Fact] void should_keep_verifying_the_replaced_key_of_the_tenants() => _rotated.Previous.ShouldContain(_first.Tenants);
    [Fact] void should_sign_the_tenants_with_a_key_of_their_own() => _first.Tenants.KeyId.ShouldNotEqual(_first.Current.KeyId);
    [Fact] void should_replace_the_key_of_the_tenants_when_the_rotation_is_raised() => _rotated.Tenants.KeyId.ShouldNotEqual(_first.Tenants.KeyId);
    [Fact] void should_give_material_stored_before_the_tenants_had_a_key_one() => IdentityKeys.Ensure(_first with { Tenants = null }, 0, false, 2, _hosts, "apps/crm identity authority", PerformanceSamples.Now).Tenants.ShouldNotBeNull();
    [Fact] void should_keep_trusting_the_replaced_authority() => _rotated.PreviousAuthorities.Single().ShouldEqual(_first.Authority.CertificatePem);
    [Fact] void should_renew_the_certificate_before_it_expires() => _nearExpiry.Server.CertificatePem.ShouldNotEqual(_first.Server.CertificatePem);
    [Fact] void should_keep_the_key_when_only_the_certificate_is_renewed() => _nearExpiry.Current.ShouldEqual(_first.Current);
    [Fact] void should_issue_again_when_the_names_change() => _renamed.Server.CertificatePem.ShouldNotEqual(_first.Server.CertificatePem);
}
#endif
