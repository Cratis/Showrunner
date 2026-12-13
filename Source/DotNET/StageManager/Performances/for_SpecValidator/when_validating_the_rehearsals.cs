// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_SpecValidator;

public class when_validating_the_rehearsals : Specification
{
    static IReadOnlyList<string> Validate(Performance performance, Action<RehearsalsSpec> change)
    {
        change(performance.Spec.Rehearsals);
        return SpecValidator.Validate(performance);
    }

    static RehearsalSelectionSourceSpec Source(string url) => new() { Url = url, Credential = new() { Name = "crm-rehearsal-source" } };

    [Fact] void should_accept_an_open_lock_with_a_source() => Validate(PerformanceSamples.Performance(), rehearsals =>
    {
        rehearsals.Selection = true;
        rehearsals.Switching = true;
        rehearsals.SelectionSource = Source("https://direct.example.com/environments/production/rehearsal-selection");
    }).Count.ShouldEqual(0);

    [Fact] void should_refuse_a_source_over_http() => Validate(PerformanceSamples.Performance(), rehearsals => rehearsals.SelectionSource = Source("http://direct.example.com/lock")).Single()
        .ShouldEqual("rehearsals.selectionSource.url must be an absolute https URL without user information or fragment.");

    [Fact] void should_refuse_a_source_without_a_credential() => Validate(PerformanceSamples.Performance(), rehearsals => rehearsals.SelectionSource = new() { Url = "https://direct.example.com/lock" }).Count.ShouldEqual(1);

    [Fact] void should_refuse_the_lock_without_authproxy() => Validate(PerformanceSamples.Performance(onboarding: false, authentication: false), rehearsals => rehearsals.Selection = true)
        .Any(problem => problem.StartsWith("rehearsals.selection and rehearsals.selectionSource need authProxy.enabled", StringComparison.Ordinal)).ShouldBeTrue();

    [Fact] void should_refuse_switching_in_a_published_application() => Validate(PerformanceSamples.PublishedPerformance(), rehearsals => rehearsals.Switching = true).Count.ShouldEqual(1);
}
#endif
