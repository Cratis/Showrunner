// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductAvailability.when_reducing;

/// <summary>
/// A product reports who its rehearsals are there for, then changes it for one rehearsal and nothing else: the operator sees
/// who each rehearsal is for in the last declaration, and the change says which rehearsal changed.
/// </summary>
public class who_rehearsals_are_there_for : a_product_that_reports<ProductAvailability>
{
    async Task Because() => await Happened(
        Declares(Production, "1.0.0", [Guests.Plus]) with
        {
            Rehearsals = [Rehearsal("Staging"), Rehearsal("Demo")],
            RehearsalAccess = [Access("Staging", Guests.Plus)]
        },
        Declares(Production, "1.1.0", [Guests.Plus]) with
        {
            Rehearsals = [Rehearsal("Staging"), Rehearsal("Demo")],
            RehearsalAccess = [Access("Staging", Guests.Preview)]
        });

    [Fact] void should_hold_who_the_rehearsals_are_for_in_the_last_declaration() => Built.Environments.Single().RehearsalAccess!.Single().Availability.Single().Audiences.ShouldEqual([Guests.Preview]);
    [Fact] void should_say_which_rehearsal_changed() => Built.Changes.Last().Changed.ShouldEqual([new DeclaredItem(DeclaredItemKind.Rehearsal, "Staging")]);

    static RehearsalDeclaration Rehearsal(string name) => new(name, string.Empty, [], []);

    static RehearsalAccessDeclaration Access(string rehearsal, AudienceName audience) => new(rehearsal, [new([audience], [])], []);
}
#endif
