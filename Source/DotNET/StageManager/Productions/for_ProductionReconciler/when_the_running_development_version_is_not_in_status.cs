// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_running_development_version_is_not_in_status : a_production_reconciliation
{
    async Task Establish()
    {
        await Reconcile();
        ChronicleContainer.Image = "cratis/chronicle:19.148.0-development";
        _production.Status = new();
        _production.Spec.Version = "19.148.0-development";
    }

    Task Because() => Reconcile();

    [Fact] void should_warn_about_the_development_version() => _production.Status.Conditions.ShouldContain(condition =>
        condition.Type == ProductionConditions.ChronicleVersionForProduction && condition.Status == "False" && condition.Reason == "DevelopmentVersion");
    [Fact] void should_continue_reconciling() => _phase.ShouldEqual(ProductionPhase.Progressing);
    [Fact] void should_record_the_applied_version() => _production.Status.Version.ShouldEqual("19.148.0-development");
}
#endif
