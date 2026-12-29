// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_a_new_development_version_is_reconciled_twice : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Version = "19.148.0-development";
        return spec;
    }

    Task Establish() => Reconcile();

    Task Because() => Reconcile();

    [Fact] void should_still_refuse_the_development_version() => Condition(ProductionConditions.ChronicleVersionForProduction).Reason.ShouldEqual("DevelopmentVersionRefused");
    [Fact] void should_still_be_blocked() => _phase.ShouldEqual(ProductionPhase.Blocked);
    [Fact] void should_apply_nothing_on_either_run() => _cluster.Applied.ShouldBeEmpty();
    [Fact] void should_not_record_a_database() => _cluster.StatusWritten!.Status.Database.ShouldEqual(string.Empty);
    [Fact] void should_not_record_a_version() => _cluster.StatusWritten!.Status.Version.ShouldEqual(string.Empty);
}
#endif
