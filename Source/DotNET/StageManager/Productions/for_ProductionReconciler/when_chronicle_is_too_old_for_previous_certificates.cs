// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_chronicle_is_too_old_for_previous_certificates : a_production_reconciliation
{
    async Task Because()
    {
        _production.Spec.Version = "16.33.0";
        await Reconcile();
    }

    [Fact] void should_warn_without_blocking_chronicle() => Condition(ProductionConditions.EncryptionCertificateReady).Reason.ShouldEqual("ChronicleTooOld");
    [Fact] void should_not_create_an_encryption_secret() => _cluster.SecretCreationAttempts.ShouldBeEmpty();
    [Fact] void should_use_the_tls_keystore() => Environment("Cratis__Chronicle__EncryptionCertificate__CertificatePath")!.Value.ShouldEqual("/run/secrets/chronicle-tls/keystore.p12");
    [Fact] void should_use_the_tls_keystore_password_from_its_secret() => Environment("Cratis__Chronicle__EncryptionCertificate__CertificatePassword")!.ValueFrom.SecretKeyRef.Name.ShouldEqual("ledger-chronicle-keystore");
}
#endif
