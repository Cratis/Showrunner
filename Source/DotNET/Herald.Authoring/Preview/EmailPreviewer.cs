// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Authoring.Products;
using Cratis.Showrunner.Herald.Contracts.Emails;
using Cratis.Showrunner.Herald.Rendering;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Authoring.Preview;

/// <summary>
/// Renders what an email would look like with Herald's own renderer: the code a product renders its emails with, so a preview
/// or a test send is the email the product sends for the same template, values and look, byte for byte.
/// </summary>
/// <remarks>
/// The template is checked against the rules of the kind exactly as the product checks it, from the kind the product declared.
/// A template that breaks them is a problem the operator reads, and not an exception.
/// </remarks>
public static class EmailPreviewer
{
    /// <summary>
    /// Renders an email.
    /// </summary>
    /// <param name="declared">What the product declared for the environment.</param>
    /// <param name="template">The template to render.</param>
    /// <param name="values">The values, by the names the kind declares.</param>
    /// <param name="look">The look to render with; the look the product declared when <see langword="null"/>.</param>
    /// <returns>The preview, or why it can not be made.</returns>
    public static EmailPreview Render(EnvironmentEmailKinds? declared, OperatorTemplate template, IReadOnlyDictionary<string, string> values, OperatorLook? look = null)
    {
        var kind = declared?.Kinds.FirstOrDefault(known => known.Kind == template.Kind);
        if (declared is null || kind is null)
        {
            return EmailPreview.Failed($"The product does not declare the email '{template.Kind}'.");
        }

        var options = Options.Create(new HeraldOptions());
        var manifest = new EmailManifest([.. kind.Values.Select(value => new EmailValueDeclaration(value.Name, value.Required))]);
        var emailKind = new EmailKind(template.Kind);
        var language = new EmailLanguage(template.Language);
        try
        {
            TemplateTags.Check(emailKind, "subject", template.Subject, manifest);
            TemplateTags.Check(emailKind, "preview text", template.Preview, manifest);
            TemplateTags.Check(emailKind, "body", template.Body, manifest);

            var email = new EmailTemplate(emailKind, language, manifest, template.Subject.Trim(), template.Preview.Trim(), template.Body);
            var rendered = new EmailRenderer(new TemplateStore(options), new EmailImages(options), options).Render(
                email,
                values,
                new EmailLookOptions
                {
                    BrandColor = look?.BrandColor ?? declared.BrandColor,
                    Footer = look?.Footer ?? declared.Footer
                });
            return new(true, rendered.Subject, rendered.Html, rendered.Text, string.Empty);
        }
        catch (EmailCannotBeRendered problem)
        {
            return EmailPreview.Failed(problem.Message);
        }
    }
}
