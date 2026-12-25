// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.Products;

namespace Cratis.Showrunner.Herald.Authoring.Preview.for_EmailPreviewer.when_previewing;

/// <summary>
/// There is nothing to preview for a kind the product never declared.
/// </summary>
public class a_kind_the_product_does_not_declare : Specification
{
    EmailPreview _preview;

    void Because() => _preview = EmailPreviewer.Render(null, new OperatorTemplate("production", "invitation", "en", "Hello", string.Empty, "<p>Hi</p>", "r1"), new Dictionary<string, string>());

    [Fact] void should_not_render() => _preview.Succeeded.ShouldBeFalse();

    [Fact] void should_say_the_product_does_not_declare_it() => _preview.Problem.ShouldContain("does not declare");
}
#endif
