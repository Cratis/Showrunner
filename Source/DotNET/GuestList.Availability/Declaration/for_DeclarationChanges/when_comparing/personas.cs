// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// Ada has the same audiences in another order, Bob gets another audience, Cleo is new and Dag is gone.
/// </summary>
public class personas : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { Personas = Keyed(Persona, Declared("Ada", "Plus", "Gold"), Declared("Bob", "Plus"), Declared("Dag", "Plus")) },
        Declarations.None with { Personas = Keyed(Persona, Declared("Ada", "Gold", "Plus"), Declared("Bob", "Plus", "Preview"), Declared("Cleo", "Gold")) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(PersonaNoLongerDeclared), typeof(PersonaChanged), typeof(PersonaDeclared)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => ((PersonaNoLongerDeclared)_changes[0]).Name.ShouldEqual("Dag");
    [Fact] void should_give_the_audiences_of_the_changed_one() => ((PersonaChanged)_changes[1]).Audiences.Select(audience => audience.Value).ShouldEqual(["Plus", "Preview"]);
    [Fact] void should_declare_the_new_one() => ((PersonaDeclared)_changes[2]).Name.ShouldEqual("Cleo");

    static string Persona(PersonaDeclared persona) => persona.Name;

    static PersonaDeclared Declared(string name, params string[] audiences) =>
        new(_product, _environment, name, [.. audiences.Select(audience => new AudienceName(audience))]);
}
#endif
