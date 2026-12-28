// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_a_new_production_creates_its_encryption_certificate : a_production_reconciliation
{
    const string Secret = "ledger-chronicle-encryption";
    V1Secret _secret;
    string _password;
    bool _hasExpectedKey;
    bool _hasExpectedUsages;
    bool _hasExpectedValidity;

    async Task Because()
    {
        _cluster.SecretValues.Remove("apps/ledger-chronicle-tls/keystore.p12");
        _cluster.SecretValues.Remove("apps/ledger-chronicle-keystore/password");
        await Reconcile();
        _secret = _cluster.AppliedNamed<V1Secret>(Secret)!;
        _password = _cluster.AppliedSecretValue(Secret, "active.password")!;
        using var certificate = X509CertificateLoader.LoadPkcs12(_secret.Data["active.p12"], _password);
        using var rsa = certificate.GetRSAPrivateKey();
        _hasExpectedKey = rsa?.KeySize == 3072;
        _hasExpectedUsages = certificate.Extensions.OfType<X509KeyUsageExtension>().Single().KeyUsages ==
            (X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment);
        var now = DateTime.UtcNow;
        _hasExpectedValidity = Math.Abs((certificate.NotBefore.ToUniversalTime() - now.AddDays(-1)).TotalMinutes) < 5 &&
            Math.Abs((certificate.NotAfter.ToUniversalTime() - now.AddYears(10)).TotalMinutes) < 5;

        _cluster.SecretValues["apps/ledger-chronicle-tls/keystore.p12"] = "issued";
        await Reconcile();
    }

    [Fact] void should_keep_only_the_active_pair() => _secret.Data.Keys.ShouldContainOnly(["active.p12", "active.password"]);
    [Fact] void should_keep_the_secret_on_production_deletion() => (_secret.Metadata.OwnerReferences?.Count ?? 0).ShouldEqual(0);
    [Fact] void should_use_an_rsa_3072_private_key() => _hasExpectedKey.ShouldBeTrue();
    [Fact] void should_support_signing_and_encryption() => _hasExpectedUsages.ShouldBeTrue();
    [Fact] void should_be_valid_from_yesterday_for_about_ten_years() => _hasExpectedValidity.ShouldBeTrue();
    [Fact] void should_not_serialize_the_password_into_status() => StatusAsJson.Contains(_password, StringComparison.Ordinal).ShouldBeFalse();
    [Fact] void should_use_the_active_certificate() => Environment("Cratis__Chronicle__EncryptionCertificate__CertificatePath")!.Value.ShouldEqual("/run/secrets/chronicle-encryption/active.p12");
    [Fact] void should_not_request_a_previous_certificate() => ChronicleContainer.Env.Any(variable => variable.Name.Contains("EncryptionCertificate__Previous__", StringComparison.Ordinal)).ShouldBeFalse();
    [Fact] void should_mount_the_active_certificate_only() => Chronicle!.Spec.Template.Spec.Volumes.Single(volume => volume.Secret?.SecretName == Secret).Secret.Items.Select(item => item.Key).ShouldContainOnly(["active.p12"]);
}
#endif
