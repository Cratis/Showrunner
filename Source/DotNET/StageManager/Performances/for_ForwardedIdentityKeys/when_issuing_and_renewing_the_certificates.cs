// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_ForwardedIdentityKeys;

public class when_issuing_and_renewing_the_certificates : Specification
{
    ForwardedIdentityMaterial _first;
    ForwardedIdentityMaterial _soon;
    ForwardedIdentityMaterial _nearExpiry;
    bool _serverChains;

    void Because()
    {
        var hosts = PerformanceSamples.Hosts();
        var now = PerformanceSamples.Now;
        _first = ForwardedIdentityKeys.Ensure(null, 0, rotate: false, 2, hosts, now);
        _soon = ForwardedIdentityKeys.Ensure(_first, 0, rotate: false, 2, hosts, now.AddDays(300));
        _nearExpiry = ForwardedIdentityKeys.Ensure(_first, 0, rotate: false, 2, hosts, now.AddDays(340));

        using var authority = X509Certificate2.CreateFromPem(_first.Certificates.Authority.CertificatePem);
        using var server = X509Certificate2.CreateFromPem(_first.Certificates.Application.CertificatePem);
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(authority);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = now.AddDays(1).UtcDateTime;
        chain.ChainPolicy.ApplicationPolicy.Add(new("1.3.6.1.5.5.7.3.1"));
        _serverChains = chain.Build(server);
    }

    [Fact] void should_issue_a_server_certificate_the_authority_vouches_for() => _serverChains.ShouldBeTrue();
    [Fact] void should_issue_the_server_certificate_for_the_application_service() => X509Certificate2.CreateFromPem(_first.Certificates.Application.CertificatePem).MatchesHostname("crm-app").ShouldBeTrue();
    [Fact] void should_keep_the_certificates_while_they_are_far_from_expiry() => _soon.Certificates.Application.ShouldEqual(_first.Certificates.Application);
    [Fact] void should_renew_the_server_certificate_near_its_expiry() => _nearExpiry.Certificates.Application.ShouldNotEqual(_first.Certificates.Application);
    [Fact] void should_renew_it_with_the_same_authority() => _nearExpiry.Certificates.Authority.ShouldEqual(_first.Certificates.Authority);
    [Fact] void should_keep_the_key_when_renewing_certificates() => _nearExpiry.Current.ShouldEqual(_first.Current);
}
#endif
