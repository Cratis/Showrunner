// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// A rehearsal's preset and who it is there for are compared on their own: demo is as it was, beta grants another audience,
/// pilot is there for someone else, launch changes both, trial is new and spring is gone.
/// </summary>
public class rehearsals : declarations
{
    void Because() => _changes = Between(
        Declarations.None with
        {
            Rehearsals = Keyed(
                Rehearsal,
                Declared("demo", ["Plus"], ["Plus"]),
                Declared("beta", ["Plus"], ["Plus"]),
                Declared("pilot", ["Plus"], ["Plus"]),
                Declared("launch", ["Plus"], ["Plus"]),
                Declared("spring", ["Plus"], ["Plus"]))
        },
        Declarations.None with
        {
            Rehearsals = Keyed(
                Rehearsal,
                Declared("demo", ["Plus"], ["Plus"]),
                Declared("beta", ["Plus", "Preview"], ["Plus"]),
                Declared("pilot", ["Plus"], ["Staff"]),
                Declared("launch", ["Gold"], ["Staff"]),
                Declared("trial", ["Plus"], ["Plus"]))
        });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(RehearsalNoLongerDeclared), typeof(RehearsalPresetChanged), typeof(RehearsalPresetChanged), typeof(RehearsalAccessChanged), typeof(RehearsalAccessChanged), typeof(RehearsalDeclared)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => ((RehearsalNoLongerDeclared)_changes[0]).Name.Value.ShouldEqual("spring");
    [Fact] void should_give_the_preset_of_beta() => ((RehearsalPresetChanged)_changes[1]).Grants.Select(audience => audience.Value).ShouldEqual(["Plus", "Preview"]);
    [Fact] void should_change_the_preset_of_launch() => ((RehearsalPresetChanged)_changes[2]).Name.Value.ShouldEqual("launch");
    [Fact] void should_change_who_launch_is_there_for() => ((RehearsalAccessChanged)_changes[3]).Name.Value.ShouldEqual("launch");
    [Fact] void should_give_who_pilot_is_there_for() => ((RehearsalAccessChanged)_changes[4]).Availability.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Staff"]);
    [Fact] void should_declare_the_new_one() => ((RehearsalDeclared)_changes[5]).Name.Value.ShouldEqual("trial");

    static string Rehearsal(RehearsalDeclared rehearsal) => rehearsal.Name.Key;

    static RehearsalDeclared Declared(string name, string[] grants, string[] selectableBy) =>
        new(_product, _environment, name, string.Empty, [.. grants.Select(audience => new AudienceName(audience))], [new PartPath("Billing")], [OpensFor(selectableBy)], []);
}
#endif
