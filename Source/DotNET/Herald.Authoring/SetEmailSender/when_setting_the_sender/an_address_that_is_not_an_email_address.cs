// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.SetEmailSender.when_setting_the_sender;

/// <summary>
/// The sender address must be an email address.
/// </summary>
public class an_address_that_is_not_an_email_address : an_authoring_command<SetEmailSender>
{
    async Task Because() => _result = await _scenario.Execute(new SetEmailSender(Operators.Product, "production", "Ledger", "not-an-address", null, "request-3"));

    [Fact] void should_have_validation_errors() => _result.ShouldHaveValidationErrors();

    [Fact] void should_not_append_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
