// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_SystemsDetection;

public class when_detecting : Specification
{
    DetectedSystems _withBoth = DetectedSystems.None;
    DetectedSystems _otherProduction = DetectedSystems.None;
    DetectedSystems _labelled = DetectedSystems.None;

    static Performance Performance(string name, string production, bool onboarding, bool identity)
    {
        var performance = new Performance();
        performance.Metadata.Name = name;
        performance.Spec.ProductionRef = new() { Name = production };
        performance.Spec.Ingress.Enabled = true;
        performance.Spec.Ingress.Hosts = ["app.example"];
        performance.Spec.Onboarding.Enabled = onboarding;
        performance.Spec.Identity.Enabled = identity;
        return performance;
    }

    void Because()
    {
        var performances = new[] { Performance("app", "prod", true, true) };
        _withBoth = SystemsDetection.Detect(performances, "prod", false);
        _otherProduction = SystemsDetection.Detect(performances, "another", false);
        _labelled = SystemsDetection.Detect([Performance("app", "prod", false, false)], "prod", true);
    }

    [Fact] void should_find_the_lobby_at_the_public_address_of_the_performance() => _withBoth.Lobby!.Address.ShouldEqual("https://app.example");
    [Fact] void should_find_the_identity_a_performance_runs() => _withBoth.Identity.ShouldBeTrue();
    [Fact] void should_find_nothing_of_the_performances_of_another_production() => _otherProduction.ShouldEqual(DetectedSystems.None);
    [Fact] void should_find_an_identity_a_deployment_declares() => (_labelled.Identity, _labelled.Lobby).ShouldEqual((true, null));
}
#endif
