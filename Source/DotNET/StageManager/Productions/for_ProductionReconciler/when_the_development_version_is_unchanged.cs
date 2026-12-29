// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_development_version_is_unchanged : a_production_reconciliation
{
    void Establish()
    {
        _production.Spec.Version = "19.148.0-development";
        _production.Status.Version = _production.Spec.Version;
        _cluster.StatefulSetReadError = new InvalidOperationException("The recorded version should be used instead of reading the running image.");
    }

    Task Because() => Reconcile();

    [Fact] void should_warn_about_the_development_version() => _production.Status.Conditions.ShouldContain(condition =>
        condition.Type == ProductionConditions.ChronicleVersionForProduction && condition.Status == "False" && condition.Reason == "DevelopmentVersion");
    [Fact] void should_apply_chronicle() => ChronicleContainer.Image.ShouldEqual("cratis/chronicle:19.148.0-development");
    [Fact] void should_progress_instead_of_blocking() => _phase.ShouldEqual(ProductionPhase.Progressing);
}
#endif
