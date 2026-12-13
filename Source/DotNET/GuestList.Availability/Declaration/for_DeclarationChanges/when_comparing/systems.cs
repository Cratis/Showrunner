// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// The billing integration calls as it did, the assistant is now known by a name, the exporter is new and the importer no
/// longer calls.
/// </summary>
public class systems : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { Systems = Keyed(System, Declared("assistant", SystemKind.Mcp, string.Empty), Declared("billing", SystemKind.Other, "Billing"), Declared("importer", SystemKind.Api, "Importer")) },
        Declarations.None with { Systems = Keyed(System, Declared("assistant", SystemKind.Mcp, "Assistant"), Declared("billing", SystemKind.Other, "Billing"), Declared("exporter", SystemKind.Api, "Exporter")) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(SystemNoLongerDeclared), typeof(SystemChanged), typeof(SystemDeclared)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => _changes[0].ShouldEqual(new SystemNoLongerDeclared(_product, _environment, "importer"));
    [Fact] void should_say_how_the_changed_one_is_known_now() => _changes[1].ShouldEqual(new SystemChanged(_product, _environment, "assistant", SystemKind.Mcp, "Assistant"));
    [Fact] void should_declare_the_new_one() => _changes[2].ShouldEqual(Declared("exporter", SystemKind.Api, "Exporter"));

    static string System(SystemDeclared system) => system.ClientId.Value;

    static SystemDeclared Declared(string clientId, SystemKind kind, string name) => new(_product, _environment, clientId, kind, name);
}
#endif
