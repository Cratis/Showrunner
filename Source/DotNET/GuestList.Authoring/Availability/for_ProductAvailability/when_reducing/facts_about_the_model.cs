// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductAvailability.when_reducing;

/// <summary>
/// Production declares an audience, a block, a gate, a value and a persona, then changes each, starts granting every
/// declared audience and removes them again one by one but the audience.
/// </summary>
public class facts_about_the_model : a_product_that_reports<ProductAvailability>
{
    static readonly AvailabilityAlternative _plus = new([Guests.Plus], []);
    static readonly AvailabilityAlternative _preview = new([Guests.Preview], []);

    EnvironmentAvailability _changed;

    async Task Because()
    {
        await Happened(
            Declares(Production, Guests.Plus),
            new AvailabilityBlockDeclared(Guests.Product, Production, "Paid", string.Empty, string.Empty, [_plus]),
            new GateDeclared(Guests.Product, Production, "Billing", [_plus]),
            new ContextValueDeclared(Guests.Product, Production, "Billing", "plan", "string", "Host", false),
            new PersonaDeclared(Guests.Product, Production, "Ada", [Guests.Plus]),
            new AudienceChanged(Guests.Product, Production, Guests.Plus, "Plus customers", string.Empty),
            new AvailabilityBlockChanged(Guests.Product, Production, "Paid", "Paying customers", string.Empty, [_preview]),
            new GateChanged(Guests.Product, Production, "Billing", [_preview]),
            new ContextValueChanged(Guests.Product, Production, "Billing", "plan", "string", "Host", true),
            new PersonaChanged(Guests.Product, Production, "Ada", [Guests.Preview]),
            new EveryDeclaredAudienceGranted(Guests.Product, Production));
        _changed = Built.Environments.Single();

        await Happened(
            new AvailabilityBlockNoLongerDeclared(Guests.Product, Production, "Paid"),
            new GateNoLongerDeclared(Guests.Product, Production, "Billing"),
            new ContextValueNoLongerDeclared(Guests.Product, Production, "Billing", "plan"),
            new PersonaNoLongerDeclared(Guests.Product, Production, "Ada"),
            new EveryDeclaredAudienceNoLongerGranted(Guests.Product, Production));
    }

    [Fact] void should_describe_the_audience_as_changed() => _changed.Audiences.Single().Description.ShouldEqual("Plus customers");
    [Fact] void should_describe_the_block_as_changed() => _changed.Availabilities.Single().Alternatives.Single().Audiences.ShouldEqual([Guests.Preview]);
    [Fact] void should_open_the_gate_as_changed() => _changed.Gates.Single().Alternatives.Single().Audiences.ShouldEqual([Guests.Preview]);
    [Fact] void should_require_the_value_as_changed() => _changed.ContextValues.Single().Required.ShouldBeTrue();
    [Fact] void should_give_the_persona_its_audiences_as_changed() => _changed.Personas.Single().Audiences.ShouldEqual([Guests.Preview]);
    [Fact] void should_have_granted_every_declared_audience() => _changed.EveryDeclaredAudienceGranted.ShouldBeTrue();
    [Fact] void should_keep_only_the_audience() => Built.Environments.Single().Audiences.Select(_ => _.Name).ShouldEqual([Guests.Plus]);
    [Fact] void should_hold_nothing_else() => (Built.Environments.Single().Availabilities.Any() || Built.Environments.Single().Gates.Any() || Built.Environments.Single().ContextValues.Any() || Built.Environments.Single().Personas.Any()).ShouldBeFalse();
    [Fact] void should_no_longer_grant_every_declared_audience() => Built.Environments.Single().EveryDeclaredAudienceGranted.ShouldBeFalse();
    [Fact] void should_add_each_thing_once() => Built.Changes.SelectMany(_ => _.Added).Select(_ => _.Kind).ShouldEqual([DeclaredItemKind.Audience, DeclaredItemKind.Availability, DeclaredItemKind.Gate, DeclaredItemKind.ContextValue, DeclaredItemKind.Persona]);
    [Fact] void should_change_each_thing_once() => Built.Changes.SelectMany(_ => _.Changed).Select(_ => _.Kind).ShouldEqual([DeclaredItemKind.Audience, DeclaredItemKind.Availability, DeclaredItemKind.Gate, DeclaredItemKind.ContextValue, DeclaredItemKind.Persona]);
    [Fact] void should_remove_each_thing_once() => Built.Changes.SelectMany(_ => _.Removed).Select(_ => _.Kind).ShouldEqual([DeclaredItemKind.Availability, DeclaredItemKind.Gate, DeclaredItemKind.ContextValue, DeclaredItemKind.Persona]);
    [Fact] void should_not_record_a_change_for_granting_every_declared_audience() => Built.Changes.Count().ShouldEqual(14);
}
#endif
