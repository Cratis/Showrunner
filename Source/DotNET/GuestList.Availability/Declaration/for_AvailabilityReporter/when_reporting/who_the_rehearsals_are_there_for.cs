// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.given;
using Cratis.Showrunner.GuestList.Availability.Rehearsals;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.when_reporting;

/// <summary>
/// The application says who may select its rehearsals and override availability in them. It is reported for the declared
/// rehearsals that say so, under their declared names and in order; what names no declared rehearsal or says nothing is left
/// out, and when no rehearsal says anything there is nothing to report. Changing who a rehearsal is for is reported again.
/// </summary>
public class who_the_rehearsals_are_there_for : a_product_reporting
{
    readonly InMemoryDeclaredRehearsals _rehearsals = new();

    async Task Because()
    {
        _rehearsals.Set(
            [Rehearsal("Staging"), Rehearsal("Demo"), Rehearsal("Training")],
            [
                new(new RehearsalName("staging"), [Alternative(["Testers", "Rehearsers"], "tenant.region == 'eu'", "tenant.plan == 'pro'"), Alternative(["Developers"])], [Alternative(["Testers"])]),
                new(new RehearsalName("Demo"), [Alternative(["Sales"])], []),
                new(new RehearsalName("Training"), [], []),
                new(new RehearsalName("Undeclared"), [Alternative(["Testers"])], [])
            ]);
        await ReporterFor(PlusAndPreview, rehearsals: _rehearsals).Report(_eventStore);

        _rehearsals.Set([Rehearsal("Staging")], [new(new RehearsalName("Staging"), [Alternative(["Developers"])], [])]);
        await ReporterFor(PlusAndPreview, rehearsals: _rehearsals).Report(_eventStore);

        _rehearsals.Set([Rehearsal("Staging")]);
        await ReporterFor(PlusAndPreview, rehearsals: _rehearsals).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_each_time_it_changes() => _reported.Count.ShouldEqual(3);
    [Fact] void should_report_the_declared_rehearsals_that_say_who_they_are_for_in_order() => Declared().RehearsalAccess!.Select(_ => _.Rehearsal.Value).ShouldEqual(["Demo", "Staging"]);
    [Fact] void should_report_the_alternatives_that_make_a_rehearsal_selectable_in_order() => Staging().Availability.Select(Text).ShouldEqual(["Developers", "Rehearsers+Testers|tenant.plan == 'pro'+tenant.region == 'eu'"]);
    [Fact] void should_report_the_alternatives_that_allow_overrides() => Staging().OverridesAvailability.Select(Text).ShouldEqual(["Testers"]);
    [Fact] void should_report_the_changed_availability() => Declared(1).RehearsalAccess!.Single().Availability.Select(Text).ShouldEqual(["Developers"]);
    [Fact] void should_report_nothing_when_no_rehearsal_says_who_it_is_for() => Declared(2).RehearsalAccess.ShouldBeNull();

    static RehearsalDeclaration Rehearsal(string name) => new(new RehearsalName(name), string.Empty, [], []);

    static AvailabilityAlternative Alternative(string[] audiences, params string[] conditions) =>
        new([.. audiences.Select(audience => new AudienceName(audience))], conditions);

    static string Text(AvailabilityAlternative alternative) =>
        string.Join('+', alternative.Audiences.Select(audience => audience.Value)) +
        (alternative.Conditions.Any() ? $"|{string.Join('+', alternative.Conditions)}" : string.Empty);

    RehearsalAccessDeclaration Staging() => Declared().RehearsalAccess!.Single(_ => _.Rehearsal.Value == "Staging");
}
#endif
