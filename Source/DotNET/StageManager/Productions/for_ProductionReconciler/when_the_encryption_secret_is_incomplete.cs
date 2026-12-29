// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

[PerFactSpecificationLifecycle]
public class when_the_encryption_secret_is_incomplete : a_production_reconciliation
{
    [Theory]
    [InlineData("active.p12")]
    [InlineData("active.password")]
    [InlineData("previous-0.p12")]
    [InlineData("previous-0.password")]
    public async Task should_leave_the_secret_untouched_and_wait_for_its_missing_entry(string missing)
    {
        const string secretName = "ledger-chronicle-encryption";
        var entries = new[] { "active.p12", "active.password", "previous-0.p12", "previous-0.password" };
        var secret = new V1Secret
        {
            Metadata = new() { Name = secretName, NamespaceProperty = "apps" },
            Data = entries.Where(entry => entry != missing).ToDictionary(entry => entry, _ => new byte[] { 0xff }, StringComparer.Ordinal)
        };
        await _cluster.ApplyAsync(secret, CancellationToken.None);
        await Reconcile();

        Condition(ProductionConditions.EncryptionCertificateReady).Reason.ShouldEqual("Incomplete");
        Condition(ProductionConditions.EncryptionCertificateReady).Message.Contains($"'{missing}'", StringComparison.Ordinal).ShouldBeTrue();
        _cluster.SecretCreationAttempts.ShouldBeEmpty();
        ReferenceEquals(_cluster.AppliedNamed<V1Secret>(secretName), secret).ShouldBeTrue();
        Chronicle.ShouldBeNull();
    }
}
#endif
