// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.Herald.Authoring.Products;

namespace Cratis.Showrunner.Herald.Authoring.Preview;

/// <summary>
/// What an email would look like, rendered by the code that renders it in the product.
/// </summary>
/// <param name="Succeeded">Whether the email could be rendered.</param>
/// <param name="Subject">The subject.</param>
/// <param name="Html">The HTML of the email.</param>
/// <param name="Text">The plain-text alternative.</param>
/// <param name="Problem">Why it could not be rendered; empty when it could.</param>
[ReadModel]
public record EmailPreview(bool Succeeded, string Subject, string Html, string Text, string Problem)
{
    /// <summary>
    /// Previews an email of a product: the template the operator defined, or the one given as a draft being edited, with
    /// sample values.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="kind">The kind of email.</param>
    /// <param name="language">The language.</param>
    /// <param name="values">The sample values, as a JSON object of text by value name; empty for none.</param>
    /// <param name="subject">The subject of a draft; leave out to preview the template the operator defined.</param>
    /// <param name="preview">The preview text of a draft.</param>
    /// <param name="body">The body of a draft.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <returns>The preview.</returns>
    [Authorize(Policy = HeraldAuthoring.ReadPolicy)]
    public static async Task<EmailPreview> Of(Product product, string environment, string kind, string language, string? values, string? subject, string? preview, string? body, IReadModels readModels)
    {
        var declared = (await readModels.GetInstanceById<ProductEmailKinds>(product.Value))?.Of(environment);
        var decided = await readModels.GetInstanceById<ProductEmailTemplates>(product.Value);
        var held = decided?.Find(environment, kind, language);
        if (subject is null && body is null && held is null)
        {
            return Failed($"The operator has not defined '{kind}' in '{language}': give a draft to preview.");
        }

        var template = new OperatorTemplate(environment, kind, language, subject ?? held?.Subject ?? string.Empty, preview ?? held?.Preview ?? string.Empty, body ?? held?.Body ?? string.Empty, held?.RequestId ?? string.Empty);
        var look = decided?.Looks.FirstOrDefault(set => set.Environment == environment);
        Dictionary<string, string>? sample;
        try
        {
            sample = string.IsNullOrWhiteSpace(values) ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(values);
        }
        catch (JsonException)
        {
            return Failed("The sample values must be a JSON object of text, such as {\"invitation.link\":\"https://example.com\"}.");
        }

        return EmailPreviewer.Render(declared, template, sample ?? [], look);
    }

    /// <summary>
    /// Gets a preview that could not be made.
    /// </summary>
    /// <param name="problem">Why it could not.</param>
    /// <returns>The preview.</returns>
    public static EmailPreview Failed(string problem) => new(false, string.Empty, string.Empty, string.Empty, problem);
}
