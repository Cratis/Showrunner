// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_chronicle_is_downgraded_after_switching_certificates : a_production_reconciliation
{
    V1StatefulSet? _running;

    async Task Establish()
    {
        _cluster.StatefulSetsReady = true;
        await Reconcile();
        _running = Chronicle;
        _production.Spec.Version = "16.33.0";
    }

    async Task Because() => await Reconcile();

    [Fact] void should_not_apply_chronicle_again() => (_running is not null && ReferenceEquals(Chronicle, _running)).ShouldBeTrue();

    [Fact] void should_report_the_unsupported_downgrade()
    {
        var condition = Condition(ProductionConditions.EncryptionCertificateReady);
        (condition.Status, condition.Reason).ShouldEqual(("False", "DowngradeNotSupported"));
    }
}
#endif
