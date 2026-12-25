// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.Products;
using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Authoring.Preview.for_EmailPreviewer.when_previewing;

/// <summary>
/// A template that uses a value its kind does not declare is a problem the operator reads, as it is a refusal in the product.
/// </summary>
public class a_template_that_breaks_the_rules_of_its_kind : Specification
{
    EmailPreview _preview;

    void Because()
    {
        var declared = new EnvironmentEmailKinds(
            "production",
            [new DeclaredEmailKind("invitation", [new DeclaredEmailLanguage("en", true, true)], [new DeclaredEmailValue("invitation.link", true)], false)],
            "#2563eb",
            string.Empty,
            "Ledger");
        _preview = EmailPreviewer.Render(declared, new OperatorTemplate("production", "invitation", "en", "Hello", string.Empty, "<p>{{nobody.knows}}</p>", "r1"), new Dictionary<string, string> { ["invitation.link"] = "x" });
    }

    [Fact] void should_not_render() => _preview.Succeeded.ShouldBeFalse();

    [Fact] void should_say_why() => _preview.Problem.ShouldContain("nobody.knows");
}
#endif
