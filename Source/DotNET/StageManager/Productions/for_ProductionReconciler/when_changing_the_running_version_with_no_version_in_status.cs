// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_changing_the_running_version_with_no_version_in_status : a_production_reconciliation
{
    int _applyCalls;
    string _statefulSetBefore;

    async Task Establish()
    {
        await Reconcile();
        ChronicleContainer.Image = "registry.example:5000/cratis/chronicle:19.148.0@sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        Chronicle!.Spec.Template.Spec.Containers.Insert(0, new() { Name = "sidecar", Image = "example/sidecar:19.150.0-development" });
        _statefulSetBefore = JsonSerializer.Serialize(Chronicle);
        _applyCalls = _cluster.ApplyCalls;
        _production.Status = new();
        _production.Spec.Version = "19.150.0-development";
    }

    Task Because() => Reconcile();

    [Fact] void should_refuse_the_development_version() => Condition(ProductionConditions.ChronicleVersionForProduction).Reason.ShouldEqual("DevelopmentVersionRefused");
    [Fact] void should_suggest_the_running_version() => Condition(ProductionConditions.ChronicleVersionForProduction).Message.ShouldContain("19.148.0");
    [Fact] void should_be_blocked() => _phase.ShouldEqual(ProductionPhase.Blocked);
    [Fact] void should_apply_nothing() => _cluster.ApplyCalls.ShouldEqual(_applyCalls);
    [Fact] void should_keep_the_stateful_set_unchanged() => JsonSerializer.Serialize(Chronicle).ShouldEqual(_statefulSetBefore);
}
#endif
