// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.DefineEmailTemplate.when_defining_an_email_template;

/// <summary>
/// An email needs a subject.
/// </summary>
public class without_a_subject : an_authoring_command<DefineEmailTemplate>
{
    async Task Because() => _result = await _scenario.Execute(new DefineEmailTemplate(Operators.Product, "production", "invitation", "nb-NO", "", null, "<p>Hei</p>", "request-1"));

    [Fact] void should_have_validation_errors() => _result.ShouldHaveValidationErrors();

    [Fact] void should_not_append_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
