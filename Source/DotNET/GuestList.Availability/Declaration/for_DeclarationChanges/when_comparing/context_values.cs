// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// A value is its name at its scope: plan at the application stays, plan in Billing becomes required, seats in Billing is
/// new and region at the application is gone.
/// </summary>
public class context_values : declarations
{
    void Because() => _changes = Between(
        Declarations.None with { ContextValues = Keyed(Value, Declared(string.Empty, "plan", false), Declared("Billing", "plan", false), Declared(string.Empty, "region", false)) },
        Declarations.None with { ContextValues = Keyed(Value, Declared(string.Empty, "plan", false), Declared("Billing", "plan", true), Declared("Billing", "seats", false)) });

    [Fact] void should_report_only_what_changed() => Kinds().ShouldEqual([typeof(ContextValueNoLongerDeclared), typeof(ContextValueChanged), typeof(ContextValueDeclared)]);
    [Fact] void should_say_the_one_that_is_gone_is_no_longer_declared() => _changes[0].ShouldEqual(new ContextValueNoLongerDeclared(_product, _environment, string.Empty, "region"));
    [Fact] void should_say_the_changed_one_is_required_now() => _changes[1].ShouldEqual(new ContextValueChanged(_product, _environment, "Billing", "plan", "string", "Host", true));
    [Fact] void should_declare_the_new_one() => _changes[2].ShouldEqual(Declared("Billing", "seats", false));

    static string Value(ContextValueDeclared value) => Declarations.KeyOf(value.Scope, value.Name);

    static ContextValueDeclared Declared(string scope, string name, bool required) => new(_product, _environment, scope, name, "string", "Host", required);
}
#endif
