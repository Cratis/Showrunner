// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing.Events;

namespace Cratis.Showrunner.Herald.Authoring.Products.for_ProductEmailTemplates.when_reducing;

/// <summary>
/// The operator's templates are what it defined and did not remove, the later of two definitions replaces the earlier, and
/// the look and sender are the last ones set.
/// </summary>
public class a_template_that_is_defined_and_removed : Specification
{
    ProductEmailTemplates _state;

    void Because()
    {
        var context = EventContext.Empty with { EventSourceId = "ledger" };
        _state = ProductEmailTemplates.Reduce(new EmailTemplateDecided("production", "invitation", "en", "First", string.Empty, "<p>1</p>", "r1"), null, context);
        _state = ProductEmailTemplates.Reduce(new EmailTemplateDecided("production", "invitation", "en", "Second", string.Empty, "<p>2</p>", "r2"), _state, context);
        _state = ProductEmailTemplates.Reduce(new EmailTemplateDecided("production", "welcome", "en", "Welcome", string.Empty, "<p>w</p>", "r3"), _state, context);
        _state = ProductEmailTemplates.Reduce(new EmailTemplateRemovalDecided("production", "welcome", "en"), _state, context);
        _state = ProductEmailTemplates.Reduce(new EmailLookDecided("production", "#111111", "One", "r4"), _state, context);
        _state = ProductEmailTemplates.Reduce(new EmailLookDecided("production", "#222222", "Two", "r5"), _state, context);
    }

    [Fact] void should_be_for_the_product() => _state.Product.Value.ShouldEqual("ledger");

    [Fact] void should_hold_the_later_definition() => _state.Templates.Single().Subject.ShouldEqual("Second");

    [Fact] void should_not_hold_the_removed_template() => _state.Find("production", "welcome", "en").ShouldBeNull();

    [Fact] void should_hold_the_last_look() => _state.Looks.Single().BrandColor.ShouldEqual("#222222");
}
#endif
