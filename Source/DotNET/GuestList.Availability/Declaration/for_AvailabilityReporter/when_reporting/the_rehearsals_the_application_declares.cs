// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.given;
using Cratis.Showrunner.GuestList.Availability.Rehearsals;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.when_reporting;

/// <summary>
/// The rehearsals the application declares are reported with the rest of the declaration, with their presets, all in order.
/// A changed preset is a changed declaration and is reported again.
/// </summary>
public class the_rehearsals_the_application_declares : a_product_reporting
{
    readonly InMemoryDeclaredRehearsals _rehearsals = new();

    async Task Because()
    {
        _rehearsals.Set(
        [
            new(new RehearsalName("Staging"), "Before a release", [new AudienceName("Preview"), new AudienceName("Beta")], [new PartPath("Fleet/Reports"), new PartPath("Billing")]),
            new(new RehearsalName("Demo"), string.Empty, [], [])
        ]);
        await ReporterFor(PlusAndPreview, rehearsals: _rehearsals).Report(_eventStore);

        _rehearsals.Set([new(new RehearsalName("Staging"), "Before a release", [new AudienceName("Preview")], [])]);
        await ReporterFor(PlusAndPreview, rehearsals: _rehearsals).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_twice() => _reported.Count.ShouldEqual(2);
    [Fact] void should_report_the_rehearsals_in_the_order_of_their_names() => Declared().Rehearsals.Select(_ => _.Name.Value).ShouldEqual(["Demo", "Staging"]);
    [Fact] void should_report_what_the_preset_grants_in_order() => Declared().Rehearsals.Last().Grants.Select(_ => _.Value).ShouldEqual(["Beta", "Preview"]);
    [Fact] void should_report_what_the_preset_suspends_in_order() => Declared().Rehearsals.Last().Suspends.Select(_ => _.Value).ShouldEqual(["Billing", "Fleet/Reports"]);
    [Fact] void should_report_the_description() => Declared().Rehearsals.Last().Description.ShouldEqual("Before a release");
    [Fact] void should_report_the_changed_preset() => Declared(1).Rehearsals.Single().Grants.Select(_ => _.Value).ShouldEqual(["Preview"]);
}
#endif
