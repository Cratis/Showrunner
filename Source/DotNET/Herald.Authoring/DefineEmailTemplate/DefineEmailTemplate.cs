// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace Cratis.Showrunner.Herald.Authoring.DefineEmailTemplate;

/// <summary>
/// Defines the template of an email kind of a product in a language, in place of the template the product has.
/// </summary>
/// <remarks>
/// The product checks the template against the rules of the kind, which only it knows, and tells the operator when it refuses
/// it: the refusal is read with the refusals query by the id of the request, and the product's own template stays in force.
/// </remarks>
/// <param name="Product">The product the template is for.</param>
/// <param name="Environment">The environment the template is for, such as <c>production</c>.</param>
/// <param name="Kind">The kind of email, which the product declared.</param>
/// <param name="Language">The language, as a culture name such as <c>nb-NO</c>.</param>
/// <param name="Subject">The subject.</param>
/// <param name="Preview">The preview text; empty for none.</param>
/// <param name="Body">The body.</param>
/// <param name="RequestId">The id of the request, chosen by the caller so a retried command decides once.</param>
[Command]
[Authorize(Policy = HeraldAuthoring.ManagePolicy)]
public record DefineEmailTemplate(Product Product, string Environment, string Kind, string Language, string Subject, string? Preview, string Body, string RequestId) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <returns>The <see cref="EmailTemplateDecided"/> event.</returns>
    public EmailTemplateDecided Handle() => new(Environment, Kind, Language, Subject, Preview ?? string.Empty, Body, RequestId);
}

/// <summary>
/// Validates <see cref="DefineEmailTemplate"/>.
/// </summary>
public class DefineEmailTemplateValidator : CommandValidator<DefineEmailTemplate>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DefineEmailTemplateValidator"/> class.
    /// </summary>
    public DefineEmailTemplateValidator()
    {
        RuleFor(c => (string)c.Product).NotEmpty().WithMessage("Say which product the template is for.");
        RuleFor(c => c.Environment).NotEmpty().WithMessage("Say which environment the template is for.");
        RuleFor(c => c.Kind).NotEmpty().WithMessage("Say which kind of email the template is for.");
        RuleFor(c => c.Language).Must(IsCulture).WithMessage("The language must be a culture name such as nb-NO.");
        RuleFor(c => c.Subject).NotEmpty().WithMessage("An email needs a subject.");
        RuleFor(c => c.Body).NotEmpty().WithMessage("An email needs a body.");
        RuleFor(c => c.RequestId).NotEmpty().WithMessage("Give the request an id.");
    }

    static bool IsCulture(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return false;
        }

        try
        {
            CultureInfo.GetCultureInfo(language);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }
}
