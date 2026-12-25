// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.RemoveEmailTemplate;

/// <summary>
/// Removes the operator's template of an email kind of a product in a language, so the product's own template is used again.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the template is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language, as a culture name.</param>
[Command]
[Authorize(Policy = HeraldAuthoring.ManagePolicy)]
public record RemoveEmailTemplate(Product Product, string Environment, string Kind, string Language) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <returns>The <see cref="EmailTemplateRemovalDecided"/> event.</returns>
    public EmailTemplateRemovalDecided Handle() => new(Environment, Kind, Language);
}

/// <summary>
/// Validates <see cref="RemoveEmailTemplate"/>.
/// </summary>
public class RemoveEmailTemplateValidator : CommandValidator<RemoveEmailTemplate>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveEmailTemplateValidator"/> class.
    /// </summary>
    public RemoveEmailTemplateValidator()
    {
        RuleFor(c => (string)c.Product).NotEmpty().WithMessage("Say which product the template is for.");
        RuleFor(c => c.Environment).NotEmpty().WithMessage("Say which environment the template is for.");
        RuleFor(c => c.Kind).NotEmpty().WithMessage("Say which kind of email the template is for.");
        RuleFor(c => c.Language).NotEmpty().WithMessage("Say which language the template is in.");
    }
}
