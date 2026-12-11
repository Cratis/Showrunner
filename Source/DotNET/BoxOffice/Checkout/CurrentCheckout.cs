// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Receiving;
using ReactiveSubject = System.Reactive.Subjects.Subject;

namespace Cratis.Showrunner.BoxOffice.Checkout;

/// <summary>
/// Where the tenant's latest attempt to buy stands: waiting for the operator, with a checkout to go to, or refused. A tenant buys
/// one thing at a time, so only the latest attempt is kept.
/// </summary>
/// <param name="Id">The id of the tenant's stream.</param>
/// <param name="Checkout">The latest attempt.</param>
/// <param name="Status">Where it stands.</param>
/// <param name="Url">Where the customer pays; empty until the operator has opened the checkout.</param>
/// <param name="Reason">Why there is no checkout; empty unless the operator refused.</param>
[ReadModel]
public record CurrentCheckout(string Id, CheckoutId Checkout, CheckoutStatus Status, CheckoutUrl Url, CheckoutRefusal Reason)
{
    /// <summary>
    /// Observes the tenant's latest attempt to buy.
    /// </summary>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current tenant.</param>
    /// <returns>The latest attempt, again whenever the operator answers; nothing when no attempt was made.</returns>
    [Authorize(Policy = BoxOfficePolicies.ManageSeats)]
    public static ISubject<CurrentCheckout?> Latest(IReadModels readModels)
    {
        var source = readModels.Observe<CurrentCheckout>(_ => _.Id == TenantStream.Id.Value);
        return ReactiveSubject.Create<CurrentCheckout?>(
            System.Reactive.Observer.Create<CurrentCheckout?>(_ => { }, source.OnError, source.OnCompleted),
            source.Select(found => found.FirstOrDefault()));
    }

    /// <summary>
    /// Folds <see cref="CheckoutStarted"/> into the state: a new attempt replaces the one before it.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The context of the event.</param>
    /// <returns>The next state.</returns>
    public static CurrentCheckout Reduce(CheckoutStarted @event, CurrentCheckout? current, EventContext context) =>
        new(context.EventSourceId.Value, @event.Checkout, CheckoutStatus.Waiting, CheckoutUrl.NotSet, CheckoutRefusal.NotSet);

    /// <summary>
    /// Folds <see cref="OperatorOpenedCheckout"/> into the state; an answer to an attempt that was since replaced changes nothing.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <returns>The next state.</returns>
    public static CurrentCheckout? Reduce(OperatorOpenedCheckout @event, CurrentCheckout? current) =>
        current is null || current.Checkout != @event.Checkout ? current : current with { Status = CheckoutStatus.Open, Url = @event.Url };

    /// <summary>
    /// Folds <see cref="OperatorRefusedCheckout"/> into the state; an answer to an attempt that was since replaced changes nothing.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <returns>The next state.</returns>
    public static CurrentCheckout? Reduce(OperatorRefusedCheckout @event, CurrentCheckout? current) =>
        current is null || current.Checkout != @event.Checkout ? current : current with { Status = CheckoutStatus.Refused, Reason = @event.Reason };
}
