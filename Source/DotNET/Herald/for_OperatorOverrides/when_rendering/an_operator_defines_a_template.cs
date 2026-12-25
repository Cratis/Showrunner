// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Operator;
using Cratis.Showrunner.Herald.Rendering;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.for_OperatorOverrides.when_rendering;

public class an_operator_defines_a_template : given.a_templates_folder
{
    RenderedEmail _withOverride;
    RenderedEmail _norwegianFromFile;
    RenderedEmail _afterRemoval;
    RenderedEmail _withLook;
    EmailCannotBeRendered _undeclared;
    EmailCannotBeRendered _unknownKind;

    void Because()
    {
        var wrapped = Options.Create(_options);
        var overrides = new OperatorOverrides();
        var templates = new TemplateStore(wrapped, overrides);
        var renderer = new EmailRenderer(templates, new EmailImages(wrapped), wrapped, overrides);

        overrides.Replace(new(
            new Dictionary<(string Kind, string Language), TemplateOverride>
            {
                [("invitation", "en")] = new("Operator: {{inviter.name}} invited you", string.Empty, "<html><body><p>From the operator, {{product.name}}</p></body></html>")
            },
            null,
            null));
        _withOverride = renderer.Render("invitation", "en", InvitationValues);
        _norwegianFromFile = renderer.Render("invitation", "nb", InvitationValues);

        overrides.Replace(new(new Dictionary<(string Kind, string Language), TemplateOverride>(), new() { BrandColor = "#112233", Footer = "Operator footer" }, null));
        _afterRemoval = renderer.Render("invitation", "en", InvitationValues);
        _withLook = _afterRemoval;

        _undeclared = Assert.Throws<EmailCannotBeRendered>(() => templates.Validate("invitation", "en", "Hello", string.Empty, "<p>{{organisation.name}}</p>"));
        _unknownKind = Assert.Throws<EmailCannotBeRendered>(() => templates.Validate("nothing-like-this", "en", "Hello", string.Empty, "<p>hi</p>"));
    }

    [Fact] void should_use_the_operator_template_before_the_file() => _withOverride.Subject.ShouldEqual("Operator: Ada invited you");
    [Fact] void should_still_use_the_file_for_a_language_the_operator_did_not_define() => _norwegianFromFile.Subject.ShouldEqual("Ada har invitert deg til Ledger");
    [Fact] void should_fall_back_to_the_file_when_the_override_is_removed() => _afterRemoval.Subject.ShouldEqual("Ada invited you to Ledger");
    [Fact] void should_use_the_look_the_operator_set() => _withLook.Html.ShouldContain("Operator footer");
    [Fact] void should_refuse_a_template_with_a_value_the_kind_does_not_declare() => _undeclared.Message.ShouldContain("organisation.name");
    [Fact] void should_refuse_a_template_for_a_kind_the_product_does_not_send() => _unknownKind.Message.ShouldContain("nothing-like-this");
}
#endif
