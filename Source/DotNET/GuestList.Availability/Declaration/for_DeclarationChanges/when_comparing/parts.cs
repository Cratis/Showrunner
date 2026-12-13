// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// The Billing module stays, the Invoices command is gone, a Reports screen is new and what was a query at Billing/Overview
/// is a screen now: a part never changes, so it is no longer declared as the query and declared as the screen.
/// </summary>
public class parts : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { Parts = Keyed(Path, Part(DeclaredPartKind.Module, "Billing"), Part(DeclaredPartKind.Command, "Billing/Invoices"), Part(DeclaredPartKind.Query, "Billing/Overview")) },
        Declarations.None with { Parts = Keyed(Path, Part(DeclaredPartKind.Module, "Billing"), Part(DeclaredPartKind.Screen, "Billing/Overview"), Part(DeclaredPartKind.Screen, "Billing/Reports")) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(CommandNoLongerDeclared), typeof(QueryNoLongerDeclared), typeof(ScreenDeclared), typeof(ScreenDeclared)]);
    [Fact] void should_say_the_command_is_no_longer_declared() => _changes[0].ShouldEqual(new CommandNoLongerDeclared(_product, _environment, "Billing/Invoices"));
    [Fact] void should_say_the_query_is_no_longer_declared() => _changes[1].ShouldEqual(new QueryNoLongerDeclared(_product, _environment, "Billing/Overview"));
    [Fact] void should_declare_the_screen_where_the_query_was() => _changes[2].ShouldEqual(new ScreenDeclared(_product, _environment, "Billing/Overview", "Overview"));
    [Fact] void should_declare_the_new_screen() => _changes[3].ShouldEqual(new ScreenDeclared(_product, _environment, "Billing/Reports", "Reports"));

    static string Path(DeclaredPart part) => part.Path.Value;

    static DeclaredPart Part(DeclaredPartKind kind, string path) => new(kind, path, path.Split('/')[^1]);
}
#endif
