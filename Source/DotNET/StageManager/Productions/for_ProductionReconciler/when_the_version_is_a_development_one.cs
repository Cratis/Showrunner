// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_version_is_a_development_one : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Version = "19.148.0-Development";
        return spec;
    }

    Task Because() => Reconcile();

    [Fact] void should_warn_about_the_development_version() => _production.Status.Conditions.ShouldContain(condition =>
        condition.Type == "ChronicleVersionForProduction" && condition.Status == "False" && condition.Reason == "DevelopmentVersion");
    [Fact] void should_name_the_version() => Condition("ChronicleVersionForProduction").Message.ShouldContain("19.148.0-Development");
    [Fact] void should_apply_chronicle() => Chronicle.ShouldNotBeNull();
    [Fact] void should_progress_instead_of_blocking() => _phase.ShouldEqual(ProductionPhase.Progressing);
}
#endif
