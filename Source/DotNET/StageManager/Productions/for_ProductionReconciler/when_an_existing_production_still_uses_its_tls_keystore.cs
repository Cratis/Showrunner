// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_an_existing_production_still_uses_its_tls_keystore : a_production_reconciliation
{
    async Task Establish()
    {
        _cluster.StatefulSetsReady = true;
        _production.Spec.Version = "16.33.0";
        await Reconcile();

        // An older Stage Manager ran this Chronicle version with the TLS keystore.
        _production.Spec.Version = _production.Status.Version = "16.34.0";
        ChronicleContainer.Image = "cratis/chronicle:16.34.0";
    }

    async Task Because() => await Reconcile();

    [Fact] void should_create_the_encryption_secret_with_the_tls_keystore() =>
        _cluster.AppliedSecretValue(ProductionSamples.Names.ChronicleEncryption, "previous-0.p12").ShouldEqual("keystore");

    [Fact] void should_run_chronicle_with_the_encryption_secret() =>
        Chronicle!.Spec.Template.Spec.Volumes.Any(volume => volume.Secret?.SecretName == ProductionSamples.Names.ChronicleEncryption).ShouldBeTrue();
}
#endif
