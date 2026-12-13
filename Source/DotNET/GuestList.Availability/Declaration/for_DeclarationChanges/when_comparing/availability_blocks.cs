// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// Paid opens as it did, Trial opens for another audience, Beta is new and Legacy is gone. Alternatives given in another
/// order open the same way.
/// </summary>
public class availability_blocks : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { Blocks = Keyed(Block, Declared("Paid", OpensFor("Plus"), OpensFor("Gold")), Declared("Trial", OpensFor("Preview")), Declared("Legacy", OpensFor("Old"))) },
        Declarations.None with { Blocks = Keyed(Block, Declared("Paid", OpensFor("Gold"), OpensFor("Plus")), Declared("Trial", OpensFor("Plus")), Declared("Beta", OpensFor("Preview"))) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(AvailabilityBlockNoLongerDeclared), typeof(AvailabilityBlockDeclared), typeof(AvailabilityBlockChanged)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => ((AvailabilityBlockNoLongerDeclared)_changes[0]).Name.ShouldEqual("Legacy");
    [Fact] void should_declare_the_new_one() => ((AvailabilityBlockDeclared)_changes[1]).Name.ShouldEqual("Beta");
    [Fact] void should_say_how_the_changed_one_opens_now() => ((AvailabilityBlockChanged)_changes[2]).Alternatives.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Plus"]);

    static string Block(AvailabilityBlockDeclared block) => block.Name;

    static AvailabilityBlockDeclared Declared(string name, params AvailabilityAlternative[] alternatives) =>
        new(_product, _environment, name, string.Empty, string.Empty, alternatives);
}
#endif
