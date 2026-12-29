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

    [Fact] void should_refuse_the_development_version() => _production.Status.Conditions.ShouldContain(condition =>
        condition.Type == "ChronicleVersionForProduction" && condition.Status == "False" && condition.Reason == "DevelopmentVersionRefused");
    [Fact] void should_name_the_version() => Condition("ChronicleVersionForProduction").Message.ShouldContain("19.148.0-Development");
    [Fact] void should_suggest_a_production_tag() => Condition("ChronicleVersionForProduction").Message.ShouldContain("production tag");
    [Fact] void should_not_suggest_rolling_back() => Condition("ChronicleVersionForProduction").Message.Contains("back to", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
    [Fact] void should_apply_nothing() => _cluster.Applied.ShouldBeEmpty();
    [Fact] void should_be_blocked() => _phase.ShouldEqual(ProductionPhase.Blocked);
}
#endif
