// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_changing_to_another_development_version : a_production_reconciliation
{
    V1StatefulSet? _appliedChronicle;
    int _applyCalls;

    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Version = "19.148.0-development";
        return spec;
    }

    async Task Establish()
    {
        _production.Status.Version = "19.148.0-development";
        await Reconcile();
        _appliedChronicle = Chronicle;
        _applyCalls = _cluster.ApplyCalls;
    }

    async Task Because()
    {
        _production.Spec.Version = "19.150.0-development";
        await Reconcile();
    }

    [Fact] void should_refuse_the_version_change() => _production.Status.Conditions.ShouldContain(condition =>
        condition.Type == ProductionConditions.ChronicleVersionForProduction && condition.Status == "False" && condition.Reason == "DevelopmentVersionRefused");
    [Fact] void should_name_the_requested_version() => Condition(ProductionConditions.ChronicleVersionForProduction).Message.ShouldContain("19.150.0-development");
    [Fact] void should_suggest_the_last_applied_version() => Condition(ProductionConditions.ChronicleVersionForProduction).Message.ShouldContain("19.148.0-development");
    [Fact] void should_suggest_a_production_tag() => Condition(ProductionConditions.ChronicleVersionForProduction).Message.ShouldContain("production tag");
    [Fact] void should_be_blocked() => _phase.ShouldEqual(ProductionPhase.Blocked);
    [Fact] void should_apply_nothing() => _cluster.ApplyCalls.ShouldEqual(_applyCalls);
    [Fact] void should_not_replace_the_stateful_set() => ReferenceEquals(Chronicle, _appliedChronicle).ShouldBeTrue();
    [Fact] void should_keep_running_the_previous_version() => ChronicleContainer.Image.ShouldEqual("cratis/chronicle:19.148.0-development");
    [Fact] void should_keep_the_last_applied_version() => _production.Status.Version.ShouldEqual("19.148.0-development");
}
#endif
