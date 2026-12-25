// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net.Mail;

namespace Cratis.Showrunner.Herald.Authoring.RequestEmail;

/// <summary>
/// Asks a product to send an email through its own Herald.
/// </summary>
/// <remarks>
/// The product sends it only when it allowed the kind, and sends it once whatever the number of deliveries. What became of it
/// is read with the outcomes query by the id of the request. The recipient and the values are personal data: they are
/// protected where they are recorded and cross to the product only as the contract says.
/// </remarks>
/// <param name="Product">The product that sends the email.</param>
/// <param name="Environment">The environment the email is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Recipient">The address the email is for.</param>
/// <param name="RecipientName">The name of the recipient; empty for none.</param>
/// <param name="Language">The language to write in; empty for the product's default.</param>
/// <param name="Values">The values of the email, by the names its kind declares.</param>
/// <param name="RequestId">The id of the request, chosen by the caller so a retried command asks once.</param>
[Command]
[Authorize(Policy = HeraldAuthoring.ManagePolicy)]
public record RequestEmail(Product Product, string Environment, string Kind, string Recipient, string? RecipientName, string? Language, IDictionary<string, string>? Values, string RequestId) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <returns>The <see cref="EmailRequestDecided"/> event.</returns>
    public EmailRequestDecided Handle() => new(
        RequestId,
        Environment,
        Kind,
        Recipient.Trim(),
        RecipientName ?? string.Empty,
        Language ?? string.Empty,
        Values is null ? new Dictionary<string, string>() : new Dictionary<string, string>(Values));
}

/// <summary>
/// Validates <see cref="RequestEmail"/>.
/// </summary>
public class RequestEmailValidator : CommandValidator<RequestEmail>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RequestEmailValidator"/> class.
    /// </summary>
    public RequestEmailValidator()
    {
        RuleFor(c => (string)c.Product).NotEmpty().WithMessage("Say which product sends the email.");
        RuleFor(c => c.Environment).NotEmpty().WithMessage("Say which environment the email is for.");
        RuleFor(c => c.Kind).NotEmpty().WithMessage("Say which kind of email to send.");
        RuleFor(c => c.Recipient).Must(IsAddress).WithMessage("The recipient is not an email address.");
        RuleFor(c => c.RequestId).NotEmpty().WithMessage("Give the request an id.");
    }

    static bool IsAddress(string? value) => MailAddress.TryCreate(value, out var address) && address.Address == value?.Trim();
}
