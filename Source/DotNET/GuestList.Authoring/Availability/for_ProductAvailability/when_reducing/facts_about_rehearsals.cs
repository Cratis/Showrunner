// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductAvailability.when_reducing;

/// <summary>
/// Production declares demo for staff, changes its preset, declares beta for no one, then says who beta is for and no
/// longer declares demo.
/// </summary>
public class facts_about_rehearsals : a_product_that_reports<ProductAvailability>
{
    static readonly AvailabilityAlternative _staff = new(["Staff"], []);

    async Task Because() => await Happened(
        new RehearsalDeclared(Guests.Product, Production, "demo", "A demo", [Guests.Plus], [Guests.FleetReports], [_staff], []),
        new RehearsalPresetChanged(Guests.Product, Production, "demo", "A demo", [Guests.Preview], []),
        new RehearsalDeclared(Guests.Product, Production, "beta", string.Empty, [], [], [], []),
        new RehearsalAccessChanged(Guests.Product, Production, "beta", [], [_staff]),
        new RehearsalNoLongerDeclared(Guests.Product, Production, "demo"));

    EnvironmentAvailability Declared => Built.Environments.Single();

    [Fact] void should_keep_the_rehearsal_still_declared() => Declared.Rehearsals.Select(_ => _.Name.Value).ShouldEqual(["beta"]);
    [Fact] void should_say_who_it_is_for() => Declared.RehearsalAccess.Single().OverridesAvailability.Single().Audiences.Select(_ => _.Value).ShouldEqual(["Staff"]);
    [Fact] void should_say_it_for_that_rehearsal() => Declared.RehearsalAccess.Single().Rehearsal.Value.ShouldEqual("beta");
    [Fact] void should_add_each_rehearsal() => Built.Changes.SelectMany(_ => _.Added).Select(_ => _.Name).ShouldEqual(["demo", "beta"]);
    [Fact] void should_change_a_rehearsal_for_its_preset_and_for_who_it_is_for() => Built.Changes.SelectMany(_ => _.Changed).Select(_ => _.Name).ShouldEqual(["demo", "beta"]);
    [Fact] void should_remove_the_rehearsal_no_longer_declared() => Built.Changes.SelectMany(_ => _.Removed).Select(_ => _.Name).ShouldEqual(["demo"]);
}
#endif
