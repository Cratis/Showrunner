// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.SetEmailLook.when_setting_the_look;

/// <summary>
/// A valid look is decided with exactly what was asked for.
/// </summary>
public class a_valid_look : an_authoring_command<SetEmailLook>
{
    async Task Because() => _result = await _scenario.Execute(new SetEmailLook(Operators.Product, "production", "#112233", "Ledger AS", "request-2"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact]
    async Task should_append_the_decision() =>
        await _scenario.ShouldHaveAppendedEvent<SetEmailLook, EmailLookDecided>(
            Operators.Product,
            e => e.Environment == "production" && e.BrandColor == "#112233" && e.Footer == "Ledger AS" && e.RequestId == "request-2");
}
#endif
