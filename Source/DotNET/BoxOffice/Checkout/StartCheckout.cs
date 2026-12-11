// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;
using Cratis.Showrunner.BoxOffice.Seats;
using Cratis.Showrunner.BoxOffice.Suspension;

namespace Cratis.Showrunner.BoxOffice.Checkout;

/// <summary>
/// Starts buying an offer for the tenant: asks the operator to open a checkout with its payment provider. The command answers
/// with the id of the attempt; the checkout itself is whatever the operator answers, which the frontend follows with
/// <c>CurrentCheckout</c> and sends the customer to. Nothing is bought until the operator has the payment, and the seats and
/// modules then arrive as the operator's ordinary decisions.
/// </summary>
/// <param name="Offer">The offer to buy.</param>
/// <param name="Interval">How often it is charged.</param>
/// <param name="ReturnPath">Where in the product the customer comes back to after paying, as a path that starts with a slash.</param>
[Command]
[Authorize(Policy = BoxOfficePolicies.ManageSeats)]
[AllowedWhileSuspended]
public record StartCheckout(OfferId Offer, BillingInterval Interval, CheckoutReturnPath ReturnPath) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => TenantStream.Id;

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="holder">The signed-in user, who is the buyer.</param>
    /// <param name="checkout">The id of the new attempt.</param>
    /// <returns>The id of the attempt and the fact.</returns>
    /// <exception cref="CheckoutBuyerNotKnown">Thrown when the signed-in user has no subject.</exception>
    public (CheckoutId Checkout, EventForEventSourceId Started) Handle(ICurrentSeatHolder holder, [GeneratedValue] CheckoutId checkout)
    {
        var buyer = holder.Current ?? throw new CheckoutBuyerNotKnown();
        var person = new Person(buyer.IdentityProvider, buyer.Subject, PersonName.NotSet, Email.NotSet);
        return (checkout, new(TenantStream.Id, new CheckoutStarted(checkout, Offer, Interval, ReturnPath, person)) { Subject = PersonSubjects.For(person) });
    }
}

/// <summary>
/// Validates <see cref="StartCheckout"/>.
/// </summary>
public class StartCheckoutValidator : CommandValidator<StartCheckout>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StartCheckoutValidator"/> class.
    /// </summary>
    public StartCheckoutValidator()
    {
        RuleFor(c => (Guid)c.Offer).NotEqual(Guid.Empty).WithMessage("Choose what to buy.");
        RuleFor(c => (string)c.ReturnPath)
            .Must(path => path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal) && !path.Contains('\\') && path.Length <= 512)
            .WithMessage("Say where in the product the customer comes back to, as a path that starts with a single slash.");
    }
}
