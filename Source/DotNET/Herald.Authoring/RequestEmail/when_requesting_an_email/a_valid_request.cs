// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.RequestEmail.when_requesting_an_email;

/// <summary>
/// A valid request is decided with the recipient and the values, in the stream of the product.
/// </summary>
public class a_valid_request : an_authoring_command<RequestEmail>
{
    async Task Because() => _result = await _scenario.Execute(new RequestEmail(Operators.Product, "production", "invitation", " ada@example.com ", "Ada", "nb-NO", new Dictionary<string, string> { ["invitation.link"] = "https://example.com/join" }, "request-4"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact]
    async Task should_append_the_decision() =>
        await _scenario.ShouldHaveAppendedEvent<RequestEmail, EmailRequestDecided>(
            Operators.Product,
            e => e.RequestId == "request-4" && e.Kind == "invitation" && e.Recipient == "ada@example.com" && e.RecipientName == "Ada" && e.Language == "nb-NO" && e.Values["invitation.link"] == "https://example.com/join");
}
#endif
