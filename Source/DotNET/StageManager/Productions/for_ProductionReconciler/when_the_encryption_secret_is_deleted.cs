// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_encryption_secret_is_deleted : a_production_reconciliation
{
    V1StatefulSet? _running;

    async Task Establish()
    {
        _cluster.StatefulSetsReady = true;
        await Reconcile();
        _running = Chronicle;
        _cluster.Applied.Remove(_cluster.AppliedNamed<V1Secret>(ProductionSamples.Names.ChronicleEncryption)!);
    }

    async Task Because() => await Reconcile();

    [Fact] void should_not_create_a_new_encryption_secret() => _cluster.AppliedNamed<V1Secret>(ProductionSamples.Names.ChronicleEncryption).ShouldBeNull();
    [Fact] void should_not_apply_chronicle_again() => (_running is not null && ReferenceEquals(Chronicle, _running)).ShouldBeTrue();

    [Fact] void should_report_the_missing_encryption_secret()
    {
        var condition = Condition(ProductionConditions.EncryptionCertificateReady);
        (condition.Status, condition.Reason).ShouldEqual(("False", "Missing"));
    }
}
#endif
