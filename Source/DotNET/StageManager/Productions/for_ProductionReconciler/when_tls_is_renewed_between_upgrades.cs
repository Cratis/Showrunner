// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_tls_is_renewed_between_upgrades : a_production_reconciliation
{
    const string Encryption = "ledger-chronicle-encryption";
    readonly byte[] _olderKeystore = [0xff, 0xfe, 0x00];
    readonly string _password = GeneratedSecret.New();

    V1Secret? _first;
    V1Secret? _second;
    bool _copiedBeforeIssuing;
    bool _keptAfterRenewal;
    bool _keptAfterBothUpgrades;

    async Task Because()
    {
        _cluster.SecretValues["apps/ledger-chronicle-keystore/password"] = _password;
        await SetTls(_olderKeystore);
        await Reconcile();
        _first = _cluster.AppliedNamed<V1Secret>(Encryption);
        _copiedBeforeIssuing = _first is not null && _cluster.Applied.IndexOf(_first) < _cluster.Applied.IndexOf(_cluster.AppliedNamed<CertManagerCertificate>("ledger-chronicle-tls")!);
        var before = KubernetesJson.Serialize(Chronicle!);

        await SetTls([0xff, 0x00, 0xfe]);
        await Reconcile();
        _keptAfterRenewal = string.Equals(KubernetesJson.Serialize(Chronicle!), before, StringComparison.Ordinal);
        _second = _cluster.AppliedNamed<V1Secret>(Encryption);
        _production.Spec.Version = "19.263.1";
        await Reconcile();
        _keptAfterBothUpgrades = SameEntries(_first, _second) && SameEntries(_first, _cluster.AppliedNamed<V1Secret>(Encryption));
    }

    [Fact] void should_keep_one_encryption_secret() => _cluster.AppliedOf<V1Secret>().Count(secret => secret.Metadata.Name == Encryption).ShouldEqual(1);
    [Fact] void should_keep_the_exact_original_keystore() => (_first?.Data.TryGetValue("previous-0.p12", out var previous) == true && _olderKeystore.AsSpan().SequenceEqual(previous)).ShouldBeTrue();
    [Fact] void should_keep_the_original_password() => string.Equals(_cluster.AppliedSecretValue(Encryption, "previous-0.password"), _password, StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_copy_the_keystore_before_applying_the_certificate() => _copiedBeforeIssuing.ShouldBeTrue();
    [Fact] void should_not_attempt_to_recreate_the_encryption_secret() => _cluster.SecretCreationAttempts.Count(name => name == Encryption).ShouldEqual(1);
    [Fact] void should_keep_both_certificate_pairs_across_upgrades() => _keptAfterBothUpgrades.ShouldBeTrue();
    [Fact] void should_not_roll_chronicle_on_tls_renewal_alone() => _keptAfterRenewal.ShouldBeTrue();

    static bool SameEntries(V1Secret? first, V1Secret? second) => first?.Data is { Count: 4 } entries && second?.Data is { Count: 4 } other &&
        entries.All(pair => other.TryGetValue(pair.Key, out var bytes) && pair.Value.AsSpan().SequenceEqual(bytes));

    Task SetTls(byte[] keystore) => _cluster.ApplyAsync(new V1Secret
    {
        Metadata = new() { Name = "ledger-chronicle-tls", NamespaceProperty = "apps" },
        Data = new Dictionary<string, byte[]>(StringComparer.Ordinal) { ["keystore.p12"] = keystore }
    }, CancellationToken.None);
}
#endif
