// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

public class when_a_vault_snapshot_is_requested_of_a_development_vault : an_understudy_reconciliation
{
    protected override bool Vault => true;

    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.Keys = UnderstudySamples.Keys();
        return spec;
    }

    void Establish()
    {
        _cluster.Production.Spec.Vault = new() { Mode = "Managed", Managed = new() { Tier = "Development" } };
        _understudy.Metadata.Annotations = new Dictionary<string, string> { [UnderstudyMetadata.VaultSnapshotAnnotation] = "2026-03-15T12:00" };
    }

    async Task Because() => await Reconcile();

    [Fact] void should_not_start_a_job() => _cluster.Created.OfType<V1Job>().ShouldBeEmpty();
    [Fact] void should_refuse_the_snapshot() => Condition(UnderstudyConditions.VaultSnapshotAccepted).Status.ShouldEqual("False");
    [Fact] void should_say_why() => Condition(UnderstudyConditions.VaultSnapshotAccepted).Reason.ShouldEqual("FileStorage");
    [Fact] void should_still_back_up_the_keys() => KeysCronJob.ShouldNotBeNull();
}
#endif
