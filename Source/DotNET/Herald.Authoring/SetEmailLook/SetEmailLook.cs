// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;

namespace Cratis.Showrunner.Herald.Authoring.SetEmailLook;

/// <summary>
/// Sets the look shared by every email of a product: its brand color and footer.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the look is for.</param>
/// <param name="BrandColor">The brand color, as <c>#rrggbb</c>.</param>
/// <param name="Footer">The footer.</param>
/// <param name="RequestId">The id of the request, chosen by the caller so a retried command decides once.</param>
[Command]
[Authorize(Policy = HeraldAuthoring.ManagePolicy)]
public record SetEmailLook(Product Product, string Environment, string BrandColor, string Footer, string RequestId) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <returns>The <see cref="EmailLookDecided"/> event.</returns>
    public EmailLookDecided Handle() => new(Environment, BrandColor, Footer, RequestId);
}

/// <summary>
/// Validates <see cref="SetEmailLook"/>.
/// </summary>
public partial class SetEmailLookValidator : CommandValidator<SetEmailLook>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetEmailLookValidator"/> class.
    /// </summary>
    public SetEmailLookValidator()
    {
        RuleFor(c => (string)c.Product).NotEmpty().WithMessage("Say which product the look is for.");
        RuleFor(c => c.Environment).NotEmpty().WithMessage("Say which environment the look is for.");
        RuleFor(c => c.BrandColor).Must(color => Color.IsMatch(color ?? string.Empty)).WithMessage("The brand color must be written as #rrggbb.");
        RuleFor(c => c.RequestId).NotEmpty().WithMessage("Give the request an id.");
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Color { get; }
}
