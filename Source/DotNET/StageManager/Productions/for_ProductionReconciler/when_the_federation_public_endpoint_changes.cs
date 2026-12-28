// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_federation_public_endpoint_changes : a_production_reconciliation
{
    const string NewEndpoint = "https://new-federation.example.com:35100";
    const string Secret = "ledger-chronicle-encryption";
    bool _keptTheSecret;

    async Task Because()
    {
        _production.Spec.Federation.Enabled = true;
        _production.Spec.Federation.Hosted = new() { Enabled = true, PublicEndpoint = "https://federation.example.com:35100", TrustDomain = "example" };
        await Reconcile();
        var before = _cluster.AppliedNamed<V1Secret>(Secret);
        _production.Spec.Federation.Hosted.PublicEndpoint = NewEndpoint;
        await Reconcile();
        _keptTheSecret = before is not null && ReferenceEquals(before, _cluster.AppliedNamed<V1Secret>(Secret));
    }

    [Fact] void should_keep_the_encryption_secret_unchanged() => _keptTheSecret.ShouldBeTrue();
    [Fact] void should_keep_chronicle_advertising_the_configured_endpoint() => Environment("Cratis__Chronicle__Federation__Hosted__PublicEndpoint")!.Value.ShouldEqual(NewEndpoint);
    [Fact] void should_cover_the_new_public_host_in_the_tls_certificate() => _cluster.AppliedNamed<CertManagerCertificate>("ledger-chronicle-tls")!.Spec["dnsNames"]!.AsArray().Select(name => name!.GetValue<string>()).ShouldContain("new-federation.example.com");
}
#endif
