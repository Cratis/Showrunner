// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.RemoveEmailTemplate.when_removing_an_email_template;

/// <summary>
/// Removing a template is decided in the stream of the product.
/// </summary>
public class a_template : an_authoring_command<RemoveEmailTemplate>
{
    async Task Because() => _result = await _scenario.Execute(new RemoveEmailTemplate(Operators.Product, "production", "invitation", "nb-NO"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact]
    async Task should_append_the_decision() =>
        await _scenario.ShouldHaveAppendedEvent<RemoveEmailTemplate, EmailTemplateRemovalDecided>(
            Operators.Product,
            e => e.Environment == "production" && e.Kind == "invitation" && e.Language == "nb-NO");
}
#endif
