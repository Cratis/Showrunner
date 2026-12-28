// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Performances.for_PerformancePreparation;

public class when_a_running_performance_that_names_no_personas_is_changed : a_preparation
{
    void Establish()
    {
        _performance.Spec.Identity = new() { Enabled = true, Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10" };
        _performance.Spec.Onboarding.Personas = [];
        _performance.Status.ObservedGeneration = _performance.Metadata.Generation!.Value - 1;
        _performance.Status.Conditions = [new() { Type = "SpecValid", Status = "True", Reason = "Valid" }];
    }

    // The refusal is recorded for the changed spec, and holds the next time too.
    async Task Because()
    {
        await Prepare();
        await Prepare();
    }

    [Fact] void should_not_prepare_the_performance() => _prepared.ShouldBeNull();
    [Fact] void should_be_blocked() => _status.Phase.ShouldEqual(PerformancePhase.Blocked);
    [Fact] void should_refuse_the_spec() => Conditions.ShouldEqual("SpecValid=False/InvalidSpec");
}
#endif
