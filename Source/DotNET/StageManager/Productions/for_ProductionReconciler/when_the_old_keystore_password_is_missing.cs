// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_old_keystore_password_is_missing : a_production_reconciliation
{
    async Task Because()
    {
        _cluster.SecretValues.Remove("apps/ledger-chronicle-keystore/password");
        await Reconcile();
    }

    [Fact] void should_report_the_missing_password() => Condition(ProductionConditions.EncryptionCertificateReady).Reason.ShouldEqual("KeystorePasswordMissing");
    [Fact] void should_not_generate_the_encryption_secret_or_a_replacement_password() => _cluster.SecretCreationAttempts.ShouldBeEmpty();
    [Fact] void should_not_apply_a_certificate() => _cluster.AppliedOf<CertManagerCertificate>().ShouldBeEmpty();
    [Fact] void should_not_apply_chronicle() => Chronicle.ShouldBeNull();
}
#endif
