// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductAvailability.when_reducing;

/// <summary>
/// A product reports the rehearsals it declares with their presets, then changes the preset of one: the operator sees the
/// rehearsals of the last declaration, and the change says which rehearsal changed.
/// </summary>
public class declared_rehearsals : a_product_that_reports<ProductAvailability>
{
    async Task Because() => await Happened(
        Declares(Production, "1.0.0", [Guests.Plus]) with
        {
            Rehearsals = [Rehearsal("Staging", [Guests.Plus], []), Rehearsal("Demo", [], ["Fleet"])]
        },
        Declares(Production, "1.1.0", [Guests.Plus]) with
        {
            Rehearsals = [Rehearsal("Staging", [Guests.Plus, Guests.Preview], []), Rehearsal("Demo", [], ["Fleet"])]
        });

    [Fact] void should_hold_the_rehearsals_in_the_order_of_their_names() => Built.Environments.Single().Rehearsals!.Select(_ => _.Name.Value).ShouldEqual(["Demo", "Staging"]);
    [Fact] void should_hold_the_preset_of_the_last_declaration() => Built.Environments.Single().Rehearsals!.Single(_ => _.Name == "Staging").Grants.Select(_ => _.Value).ShouldEqual(["Plus", "Preview"]);
    [Fact] void should_add_the_rehearsals_in_the_first_report() => Built.Changes.First().Added.Where(_ => _.Kind == DeclaredItemKind.Rehearsal).Select(_ => _.Name).ShouldEqual(["Demo", "Staging"]);
    [Fact] void should_say_which_rehearsal_changed() => Built.Changes.Last().Changed.ShouldEqual([new DeclaredItem(DeclaredItemKind.Rehearsal, "Staging")]);

    static RehearsalDeclaration Rehearsal(string name, AudienceName[] grants, Contracts.Suspensions.PartPath[] suspends) => new(name, string.Empty, grants, suspends);
}
#endif
