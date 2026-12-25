// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.given;

namespace Cratis.Showrunner.Herald.Authoring.DefineEmailTemplate.when_defining_an_email_template;

/// <summary>
/// A caller the host's policy does not admit may not define a template.
/// </summary>
public class a_caller_that_is_not_an_operator : an_authoring_command<DefineEmailTemplate>
{
    protected override System.Security.Claims.ClaimsPrincipal Principal => Operators.Somebody;

    async Task Because() => _result = await _scenario.Execute(new DefineEmailTemplate(Operators.Product, "production", "invitation", "nb-NO", "Subject", null, "<p>Hei</p>", "request-1"));

    [Fact] void should_not_be_authorized() => _result.IsAuthorized.ShouldBeFalse();

    [Fact] void should_not_append_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
