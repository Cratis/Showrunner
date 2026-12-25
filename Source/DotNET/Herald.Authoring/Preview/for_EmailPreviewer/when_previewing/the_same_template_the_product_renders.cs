// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.Products;
using Cratis.Showrunner.Herald.Contracts.Emails;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Rendering;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Authoring.Preview.for_EmailPreviewer.when_previewing;

/// <summary>
/// A preview is byte-identical to the email the product renders for the same template, values and look: the product's own
/// <see cref="EmailRenderer"/> reads the template from a folder, and the operator's preview uses the same renderer.
/// </summary>
public class the_same_template_the_product_renders : Specification
{
    string _folder;
    RenderedEmail _rendered;
    EmailPreview _preview;

    void Establish()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"herald-preview-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "invitation.json"), """{ "values": [ { "name": "invitation.link", "required": true }, { "name": "inviter.name" } ] }""");
        File.WriteAllText(
            Path.Combine(_folder, "invitation.en.html"),
            "---\nsubject: {{inviter.name}} invited you\npreview: Join now\n---\n<html><head><style>a { color: {{look.brandColor}}; }</style></head><body><p>Hello</p><a href=\"{{invitation.link}}\">Join</a><footer>{{look.footer}}</footer></body></html>");
    }

    void Destroy() => Directory.Delete(_folder, recursive: true);

    void Because()
    {
        var options = Options.Create(new HeraldOptions { TemplatesFolder = _folder });
        var values = new Dictionary<string, string> { ["invitation.link"] = "https://example.com/join?a=1&b=2", ["inviter.name"] = "Ada <script>" };
        _rendered = new EmailRenderer(new TemplateStore(options), new EmailImages(options), options)
            .Render(new EmailKind("invitation"), new EmailLanguage("en"), values);

        var declared = new EnvironmentEmailKinds(
            "production",
            [new DeclaredEmailKind("invitation", [new DeclaredEmailLanguage("en", true, true)], [new DeclaredEmailValue("invitation.link", true), new DeclaredEmailValue("inviter.name", false)], false)],
            new EmailLookOptions().BrandColor,
            new EmailLookOptions().Footer,
            "Ledger");
        var template = new OperatorTemplate(
            "production",
            "invitation",
            "en",
            "{{inviter.name}} invited you",
            "Join now",
            "<html><head><style>a { color: {{look.brandColor}}; }</style></head><body><p>Hello</p><a href=\"{{invitation.link}}\">Join</a><footer>{{look.footer}}</footer></body></html>",
            "r1");
        _preview = EmailPreviewer.Render(declared, template, values);
    }

    [Fact] void should_render() => _preview.Succeeded.ShouldBeTrue();

    [Fact] void should_have_the_same_subject() => _preview.Subject.ShouldEqual(_rendered.Subject);

    [Fact] void should_have_the_same_html() => _preview.Html.ShouldEqual(_rendered.Html);

    [Fact] void should_have_the_same_text() => _preview.Text.ShouldEqual(_rendered.Text);
}
#endif
