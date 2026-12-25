// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.SetEmailLook.when_setting_the_look;

/// <summary>
/// The brand color is written as #rrggbb.
/// </summary>
public class a_color_that_is_not_a_hex_color : an_authoring_command<SetEmailLook>
{
    async Task Because() => _result = await _scenario.Execute(new SetEmailLook(Operators.Product, "production", "blue", "Ledger AS", "request-2"));

    [Fact] void should_have_validation_errors() => _result.ShouldHaveValidationErrors();

    [Fact] void should_not_append_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
