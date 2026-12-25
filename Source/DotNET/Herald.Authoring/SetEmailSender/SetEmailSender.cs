// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net.Mail;

namespace Cratis.Showrunner.Herald.Authoring.SetEmailSender;

/// <summary>
/// Sets who the emails of a product come from. It carries no credential: the mail server and its password stay in the
/// product's configuration and secrets.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the sender is for.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="Address">The address the emails come from.</param>
/// <param name="ReplyTo">The address replies go to; empty for none.</param>
/// <param name="RequestId">The id of the request, chosen by the caller so a retried command decides once.</param>
[Command]
[Authorize(Policy = HeraldAuthoring.ManagePolicy)]
public record SetEmailSender(Product Product, string Environment, string DisplayName, string Address, string? ReplyTo, string RequestId) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <returns>The <see cref="EmailSenderDecided"/> event.</returns>
    public EmailSenderDecided Handle() => new(Environment, DisplayName, Address, ReplyTo ?? string.Empty, RequestId);
}

/// <summary>
/// Validates <see cref="SetEmailSender"/>.
/// </summary>
public class SetEmailSenderValidator : CommandValidator<SetEmailSender>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetEmailSenderValidator"/> class.
    /// </summary>
    public SetEmailSenderValidator()
    {
        RuleFor(c => (string)c.Product).NotEmpty().WithMessage("Say which product the sender is for.");
        RuleFor(c => c.Environment).NotEmpty().WithMessage("Say which environment the sender is for.");
        RuleFor(c => c.DisplayName).NotEmpty().WithMessage("The sender needs a display name.");
        RuleFor(c => c.Address).Must(IsAddress).WithMessage("The sender address is not an email address.");
        RuleFor(c => c.ReplyTo).Must(IsAddress).When(c => !string.IsNullOrEmpty(c.ReplyTo)).WithMessage("The reply-to address is not an email address.");
        RuleFor(c => c.RequestId).NotEmpty().WithMessage("Give the request an id.");
    }

    static bool IsAddress(string? value) => MailAddress.TryCreate(value, out var address) && address.Address == value?.Trim();
}
