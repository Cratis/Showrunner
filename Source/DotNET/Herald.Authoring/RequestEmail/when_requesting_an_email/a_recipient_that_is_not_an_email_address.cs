// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.RequestEmail.when_requesting_an_email;

/// <summary>
/// The recipient must be an email address.
/// </summary>
public class a_recipient_that_is_not_an_email_address : an_authoring_command<RequestEmail>
{
    async Task Because() => _result = await _scenario.Execute(new RequestEmail(Operators.Product, "production", "invitation", "ada", null, null, null, "request-4"));

    [Fact] void should_have_validation_errors() => _result.ShouldHaveValidationErrors();

    [Fact] void should_not_append_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
