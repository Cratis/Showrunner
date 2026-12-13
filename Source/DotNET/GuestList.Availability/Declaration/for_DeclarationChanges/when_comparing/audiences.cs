// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// Plus is declared as it was, Preview is described differently, Gold is new and Retired is gone.
/// </summary>
public class audiences : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { Audiences = Keyed(Audience, Declared("Plus", "Plus customers"), Declared("Preview", "Early access"), Declared("Retired", "Old plan")) },
        Declarations.None with { Audiences = Keyed(Audience, Declared("Plus", "Plus customers"), Declared("Preview", "Early access for everyone"), Declared("Gold", "Gold customers")) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(AudienceNoLongerDeclared), typeof(AudienceDeclared), typeof(AudienceChanged)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => ((AudienceNoLongerDeclared)_changes[0]).Name.Value.ShouldEqual("Retired");
    [Fact] void should_declare_the_new_one() => _changes[1].ShouldEqual(Declared("Gold", "Gold customers"));
    [Fact] void should_say_how_the_changed_one_is_described_now() => _changes[2].ShouldEqual(new AudienceChanged(_product, _environment, "Preview", "Early access for everyone", "availability.screenplay"));

    static string Audience(AudienceDeclared audience) => audience.Name.Value;

    static AudienceDeclared Declared(string name, string description) => new(_product, _environment, name, description, "availability.screenplay");
}
#endif
