// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// Billing opens as it did, Invoices opens for another audience, Reports is newly gated and Exports no longer is.
/// </summary>
public class gates : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { Gates = Keyed(Gate, Declared("Billing", OpensFor("Plus")), Declared("Exports", OpensFor("Plus")), Declared("Invoices", OpensFor("Plus"))) },
        Declarations.None with { Gates = Keyed(Gate, Declared("Billing", OpensFor("Plus")), Declared("Invoices", OpensFor("Gold")), Declared("Reports", OpensFor("Gold"))) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(GateNoLongerDeclared), typeof(GateChanged), typeof(GateDeclared)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => ((GateNoLongerDeclared)_changes[0]).Target.ShouldEqual("Exports");
    [Fact] void should_say_how_the_changed_one_opens_now() => ((GateChanged)_changes[1]).Alternatives.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Gold"]);
    [Fact] void should_declare_the_new_one() => ((GateDeclared)_changes[2]).Target.ShouldEqual("Reports");

    static string Gate(GateDeclared gate) => gate.Target;

    static GateDeclared Declared(string target, params AvailabilityAlternative[] alternatives) => new(_product, _environment, target, alternatives);
}
#endif
