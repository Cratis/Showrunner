// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

/// <summary>
/// The encryption Secret and the TLS Secret outlive a Production; the password of the TLS keystore does not.
/// </summary>
public class when_a_deleted_production_is_created_again : a_production_reconciliation
{
    const string Encryption = "ledger-chronicle-encryption";

    string? _reason;
    string? _message;
    bool _appliedWhileBlocked;

    async Task Because()
    {
        await _cluster.ApplyAsync(
            new V1Secret
            {
                Metadata = new() { Name = Encryption, NamespaceProperty = "apps" },
                Data = new Dictionary<string, byte[]>(StringComparer.Ordinal) { ["active.p12"] = [0xff], ["active.password"] = [0x61] }
            },
            CancellationToken.None);
        _cluster.SecretValues.Remove("apps/ledger-chronicle-keystore/password");
        await Reconcile();
        _reason = Condition(ProductionConditions.CertificatesReady).Reason;
        _message = Condition(ProductionConditions.CertificatesReady).Message;
        _appliedWhileBlocked = Chronicle is not null;

        _cluster.SecretValues.Remove("apps/ledger-chronicle-tls/keystore.p12");
        _cluster.SecretValues.Remove("apps/ledger-chronicle-tls/ca.crt");
        await Reconcile();
    }

    [Fact] void should_report_the_missing_password() => _reason.ShouldEqual("KeystorePasswordMissing");
    [Fact] void should_name_the_tls_secret_to_remove() => _message!.Contains("'ledger-chronicle-tls'", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_name_the_encryption_secret_to_keep() => _message!.Contains($"'{Encryption}'", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_not_apply_chronicle_while_the_password_is_missing() => _appliedWhileBlocked.ShouldBeFalse();
    [Fact] void should_generate_a_password_once_the_tls_secret_is_removed() => _cluster.SecretCreationAttempts.ShouldContain("ledger-chronicle-keystore");
    [Fact] void should_not_write_the_encryption_secret() => _cluster.SecretCreationAttempts.Contains(Encryption).ShouldBeFalse();
}
#endif
