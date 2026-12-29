// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_chronicle_is_downgraded_after_its_encryption_secret_is_deleted : a_production_reconciliation
{
    string _version = string.Empty;
    V1StatefulSet? _running;
    bool _keptWhenLowered;
    string? _reasonWhenLowered;

    async Task Establish()
    {
        _cluster.StatefulSetsReady = true;
        await Reconcile();
        _running = Chronicle;
        _version = _production.Spec.Version;
        _cluster.Applied.Remove(_cluster.AppliedNamed<V1Secret>(ProductionSamples.Names.ChronicleEncryption)!);
    }

    async Task Because()
    {
        _production.Spec.Version = "16.33.0";
        await Reconcile();
        _keptWhenLowered = _running is not null && ReferenceEquals(Chronicle, _running);
        _reasonWhenLowered = Condition(ProductionConditions.EncryptionCertificateReady).Reason;

        _production.Spec.Version = _version;
        await Reconcile();
    }

    [Fact] void should_not_apply_the_older_chronicle() => _keptWhenLowered.ShouldBeTrue();
    [Fact] void should_report_the_missing_encryption_secret() => _reasonWhenLowered.ShouldEqual("Missing");
    [Fact] void should_not_create_a_new_encryption_secret_when_the_version_is_raised_again() => _cluster.AppliedNamed<V1Secret>(ProductionSamples.Names.ChronicleEncryption).ShouldBeNull();
}
#endif
