// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;
using Manifest = Cratis.Arc.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_CurrentDeclarations.when_describing;

/// <summary>
/// The application gives a rehearsal twice and says who it is for under another casing, says who an undeclared rehearsal is
/// for, gives a system twice and provides a value in a slice. What counts is the last rehearsal, who it is for whatever the
/// casing, the first system, and the scope as a dotted path; everything in ordinal order.
/// </summary>
public class what_the_application_says : Specification
{
    Declarations _declarations;

    void Because() => _declarations = CurrentDeclarations.From(
        "ledger",
        "Staging",
        new Manifest.AvailabilityManifest(
            string.Empty,
            [],
            [],
            [],
            [new Manifest.ContextValueEntry("plan", "string", "Host", Manifest.Context.ContextScope.Of("Billing", "Invoices"), true)],
            []),
        true,
        [],
        [new SystemDeclaration("assistant", SystemKind.Mcp, "Assistant"), new SystemDeclaration("assistant", SystemKind.Api, "Other")],
        [
            new RehearsalDeclaration("demo", "First", [new AudienceName("Plus")], []),
            new RehearsalDeclaration("demo", "Second", [new AudienceName("Preview"), new AudienceName("Gold")], [new PartPath("Reports"), new PartPath("Billing")])
        ],
        [
            new RehearsalAccessDeclaration("Demo", [new AvailabilityAlternative([new AudienceName("Staff")], [])], []),
            new RehearsalAccessDeclaration("spring", [new AvailabilityAlternative([new AudienceName("Staff")], [])], [])
        ]);

    [Fact] void should_say_every_declared_audience_is_granted() => _declarations.EveryDeclaredAudienceGranted.ShouldBeTrue();
    [Fact] void should_declare_the_rehearsal_once() => _declarations.Rehearsals.Keys.ShouldEqual(["demo"]);
    [Fact] void should_take_the_last_rehearsal_given() => _declarations.Rehearsals["demo"].Description.ShouldEqual("Second");
    [Fact] void should_put_what_the_preset_grants_in_order() => _declarations.Rehearsals["demo"].Grants.Select(audience => audience.Value).ShouldEqual(["Gold", "Preview"]);
    [Fact] void should_put_what_the_preset_suspends_in_order() => _declarations.Rehearsals["demo"].Suspends.Select(part => part.Value).ShouldEqual(["Billing", "Reports"]);
    [Fact] void should_say_who_the_rehearsal_is_for_whatever_the_casing() => _declarations.Rehearsals["demo"].Availability.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Staff"]);
    [Fact] void should_say_no_one_may_override_in_it() => _declarations.Rehearsals["demo"].OverridesAvailability.ShouldBeEmpty();
    [Fact] void should_take_the_first_system_given() => _declarations.Systems["assistant"].Name.ShouldEqual("Assistant");
    [Fact] void should_give_the_scope_of_the_value_as_a_dotted_path() => _declarations.ContextValues.Values.Single().Scope.ShouldEqual("Billing.Invoices");
}
#endif
