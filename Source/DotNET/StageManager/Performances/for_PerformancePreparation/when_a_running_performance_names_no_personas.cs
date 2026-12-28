// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Performances.for_PerformancePreparation;

public class when_a_running_performance_names_no_personas : a_preparation
{
    void Establish()
    {
        _performance.Spec.Identity = new() { Enabled = true, Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10" };
        _performance.Spec.Onboarding.Personas = [];
        _performance.Status.ObservedGeneration = _performance.Metadata.Generation!.Value;
        _performance.Status.Conditions = [new() { Type = "SpecValid", Status = "True", Reason = "Valid" }];
    }

    // The second time reads what the first one recorded.
    async Task Because()
    {
        await Prepare();
        await Prepare();
    }

    [Fact] void should_prepare_the_performance() => _prepared.ShouldNotBeNull();
    [Fact] void should_say_that_the_personas_are_missing() => Condition("SpecValid").Reason.ShouldEqual("PersonasMissing");
    [Fact] void should_name_the_field() => Condition("SpecValid").Message.ShouldEqual(SpecValidator.PersonasMissing);
}
#endif
