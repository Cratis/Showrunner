// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.DefineEmailTemplate.when_defining_an_email_template;

/// <summary>
/// A valid template is decided with exactly what was asked for, in the stream of the product.
/// </summary>
public class a_valid_template : an_authoring_command<DefineEmailTemplate>
{
    async Task Because() => _result = await _scenario.Execute(new DefineEmailTemplate(Operators.Product, "production", "invitation", "nb-NO", "Du er invitert", null, "<p>Hei</p>", "request-1"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact]
    async Task should_append_the_decision() =>
        await _scenario.ShouldHaveAppendedEvent<DefineEmailTemplate, EmailTemplateDecided>(
            Operators.Product,
            e => e.Environment == "production" && e.Kind == "invitation" && e.Language == "nb-NO" && e.Subject == "Du er invitert" && e.Preview.Length == 0 && e.Body == "<p>Hei</p>" && e.RequestId == "request-1");
}
#endif
