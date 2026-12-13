// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_ReportedDeclarations.when_reading;

/// <summary>
/// A product reported everything it declared, then what changed, and reported from Production in between. Reading the facts
/// back for Staging gives what Staging declares now, so comparing them reports nothing.
/// </summary>
public class what_was_reported_over_time : Specification
{
    static readonly Product _product = "ledger";
    static readonly EnvironmentName _staging = "Staging";

    Declarations _now;
    Declarations _read;

    void Establish()
    {
        _now = Declared(
            grantsEveryone: false,
            parts: [new(DeclaredPartKind.Module, "Billing", "Billing"), new(DeclaredPartKind.Screen, "Billing/Overview", "Overview")],
            audiences: ["Plus", "Gold"],
            gateOpensFor: "Gold",
            personaAudiences: ["Gold"],
            rehearsalGrants: ["Gold"],
            rehearsalSelectableBy: "Staff",
            system: new SystemDeclared(_product, _staging, "assistant", SystemKind.Mcp, "Assistant"));
    }

    void Because()
    {
        var first = Declared(
            grantsEveryone: true,
            parts: [new(DeclaredPartKind.Module, "Billing", "Billing"), new(DeclaredPartKind.Query, "Billing/Overview", "Overview"), new(DeclaredPartKind.Command, "Billing/Invoices", "Invoices")],
            audiences: ["Plus", "Preview"],
            gateOpensFor: "Plus",
            personaAudiences: ["Plus"],
            rehearsalGrants: ["Plus"],
            rehearsalSelectableBy: "Plus",
            system: new SystemDeclared(_product, _staging, "assistant", SystemKind.Mcp, string.Empty));

        object[] facts =
        [
            .. DeclarationChanges.Between(_product, _staging, Declarations.None, first),
            new AudienceDeclared(_product, "Production", "Production only", string.Empty, string.Empty),
            new AudienceNoLongerDeclared(_product, "Production", "Plus"),
            .. DeclarationChanges.Between(_product, _staging, first, _now)
        ];
        _read = ReportedDeclarations.From(facts, _staging);
    }

    [Fact] void should_read_what_is_declared_now() => DeclarationChanges.Between(_product, _staging, _read, _now).ShouldBeEmpty();
    [Fact] void should_read_the_audiences_of_the_environment_only() => _read.Audiences.Keys.Order(StringComparer.Ordinal).ShouldEqual(["Gold", "Plus"]);
    [Fact] void should_read_the_part_as_the_kind_it_is_now() => _read.Parts["Billing/Overview"].Kind.ShouldEqual(DeclaredPartKind.Screen);
    [Fact] void should_read_who_the_rehearsal_is_there_for_now() => _read.Rehearsals["demo"].Availability.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Staff"]);
    [Fact] void should_read_the_preset_of_the_rehearsal_now() => _read.Rehearsals["demo"].Grants.Select(audience => audience.Value).ShouldEqual(["Gold"]);

    static Declarations Declared(
        bool grantsEveryone,
        DeclaredPart[] parts,
        string[] audiences,
        string gateOpensFor,
        string[] personaAudiences,
        string[] rehearsalGrants,
        string rehearsalSelectableBy,
        SystemDeclared system) =>
        Declarations.None with
        {
            EveryDeclaredAudienceGranted = grantsEveryone,
            Parts = parts.ToDictionary(part => part.Path.Value, StringComparer.Ordinal),
            Audiences = audiences.Select(audience => new AudienceDeclared(_product, _staging, audience, $"{audience} customers", string.Empty)).ToDictionary(audience => audience.Name.Value, StringComparer.Ordinal),
            Blocks = new Dictionary<string, AvailabilityBlockDeclared> { ["Paid"] = new(_product, _staging, "Paid", string.Empty, string.Empty, [OpensFor(gateOpensFor)]) },
            Gates = new Dictionary<string, GateDeclared> { ["Billing"] = new(_product, _staging, "Billing", [OpensFor(gateOpensFor)]) },
            ContextValues = new Dictionary<string, ContextValueDeclared> { [Declarations.KeyOf(string.Empty, "plan")] = new(_product, _staging, string.Empty, "plan", "string", gateOpensFor, false) },
            Personas = new Dictionary<string, PersonaDeclared> { ["Ada"] = new(_product, _staging, "Ada", [.. personaAudiences.Select(audience => new AudienceName(audience))]) },
            Rehearsals = new Dictionary<string, RehearsalDeclared> { ["demo"] = new(_product, _staging, "demo", string.Empty, [.. rehearsalGrants.Select(audience => new AudienceName(audience))], [new PartPath("Billing")], [OpensFor(rehearsalSelectableBy)], []) },
            Systems = new Dictionary<string, SystemDeclared> { [system.ClientId.Value] = system }
        };

    static AvailabilityAlternative OpensFor(string audience) => new([new AudienceName(audience)], []);
}
#endif
