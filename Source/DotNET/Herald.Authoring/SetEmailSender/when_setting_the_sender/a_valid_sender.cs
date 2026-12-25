// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.SetEmailSender.when_setting_the_sender;

/// <summary>
/// A valid sender is decided with exactly what was asked for, and no credential.
/// </summary>
public class a_valid_sender : an_authoring_command<SetEmailSender>
{
    async Task Because() => _result = await _scenario.Execute(new SetEmailSender(Operators.Product, "production", "Ledger", "no-reply@ledger.example", null, "request-3"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact]
    async Task should_append_the_decision() =>
        await _scenario.ShouldHaveAppendedEvent<SetEmailSender, EmailSenderDecided>(
            Operators.Product,
            e => e.DisplayName == "Ledger" && e.Address == "no-reply@ledger.example" && e.ReplyTo.Length == 0 && e.RequestId == "request-3");
}
#endif
