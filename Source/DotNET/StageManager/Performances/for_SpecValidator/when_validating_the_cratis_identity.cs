// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_SpecValidator;

public class when_validating_the_cratis_identity : Specification
{
    static IReadOnlyList<string> Validate(Action<PerformanceSpec>? change = null)
    {
        var performance = PerformanceSamples.Performance();
        performance.Spec.Identity = new() { Enabled = true, Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10" };
        change?.Invoke(performance.Spec);
        return SpecValidator.Validate(performance);
    }

    static bool Mentions(IReadOnlyList<string> problems, string text) => problems.Any(problem => problem.Contains(text, StringComparison.Ordinal));

    [Fact] void should_accept_one_that_names_its_product() => Validate().Count.ShouldEqual(0);
    [Fact] void should_need_the_id_of_the_product() => Mentions(Validate(spec => spec.Identity.Product = string.Empty), "identity.product").ShouldBeTrue();
    [Fact] void should_refuse_a_product_that_is_not_an_id() => Mentions(Validate(spec => spec.Identity.Product = "crm"), "identity.product").ShouldBeTrue();
    [Fact] void should_need_authproxy() => Mentions(Validate(spec => spec.AuthProxy.Enabled = false), "identity needs authProxy.enabled").ShouldBeTrue();
    [Fact] void should_need_a_store_of_the_application() => Mentions(Validate(spec => spec.Application.EventStores.Clear()), "identity needs application.eventStores").ShouldBeTrue();
    [Fact] void should_keep_its_store_apart_from_the_applications() => Mentions(Validate(spec => spec.Identity.EventStore = spec.Application.EventStores[0]), "identity.eventStore").ShouldBeTrue();
    [Fact] void should_refuse_a_role_authority_that_takes_its_name() => Mentions(Validate(spec => spec.AuthProxy.RoleAuthorities.Add(new() { Name = "identity", Url = "https://identity.example.com/.cratis/access/x/me" })), "roleAuthorities").ShouldBeTrue();
    [Fact] void should_need_the_personas_an_invitation_may_grant() => Mentions(Validate(spec => spec.Onboarding.Personas = [" "]), "onboarding.personas").ShouldBeTrue();
    [Fact] void should_not_need_personas_without_onboarding() => Mentions(Validate(spec => spec.Onboarding = new()), "onboarding.personas").ShouldBeFalse();
    [Fact] void should_ask_nothing_of_a_performance_that_runs_none() => SpecValidator.Validate(PerformanceSamples.Performance()).Count.ShouldEqual(0);
}
#endif
