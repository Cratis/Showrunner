// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Offering;
using Cratis.Showrunner.BoxOffice.Offering.Declaration;
using Cratis.Showrunner.BoxOffice.Receiving;
using Cratis.Showrunner.BoxOffice.Seats.Reporting;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Checkout;

/// <summary>
/// Reports to the operator that a person chose an offer to buy: <c>CheckoutRequested</c>, in the outbox under the operator's
/// organization.
/// </summary>
/// <param name="client">The <see cref="IChronicleClient"/>.</param>
/// <param name="options">The <see cref="OfferingOptions"/>, which name the audience of the operator the product reports to; <see langword="null" /> addresses nothing.</param>
[Reactor(Id)]
[OnceOnly]
public class CheckoutReporter(IChronicleClient client, IOptions<OfferingOptions>? options = null) : IReactor
{
    /// <summary>
    /// The identity of the reactor.
    /// </summary>
    public const string Id = "Cratis.Showrunner.BoxOffice.Checkout.CheckoutReporter";

    /// <summary>
    /// Maps the fact to what the operator is told.
    /// </summary>
    /// <param name="fact">The private fact.</param>
    /// <param name="tenant">The tenant.</param>
    /// <returns>The public event.</returns>
    public static CheckoutRequested PublicEventFor(CheckoutStarted fact, TenantId tenant) =>
        new(tenant, fact.Checkout, fact.Offer, fact.Interval, fact.ReturnPath, fact.Buyer);

    /// <summary>
    /// Reports a checkout that was started.
    /// </summary>
    /// <param name="event">The fact.</param>
    /// <param name="context">The <see cref="EventContext"/>.</param>
    /// <param name="delivery">The <see cref="ReactorDelivery"/>.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="OrganizationNotKnown">Thrown when the operator has not yet told which organization the tenant is.</exception>
    /// <exception cref="SeatNotReported">Thrown when the outbox refuses the report.</exception>
    public async Task Started(CheckoutStarted @event, EventContext context, ReactorDelivery delivery)
    {
        var eventStore = await client.GetEventStore(context.EventStore, context.Namespace);

        // The organization is answered from the event log, not from a read model: a read model can be behind the facts.
        var identified = await eventStore.EventLog.GetForEventSourceIdAndEventTypes(
            TenantStream.Id,
            [eventStore.EventTypes.GetEventTypeFor(typeof(TenantOrganizationIdentified))]);
        if (identified.Count == 0 || identified[^1].Content is not TenantOrganizationIdentified { Organization: var organization })
        {
            throw new OrganizationNotKnown(context.Namespace);
        }

        var publicEvent = PublicEventFor(@event, new TenantId(context.Namespace.Value));
        using var audience = options?.Value.AddressedToOperator();
        var result = await eventStore.GetEventSequence(EventSequenceId.Outbox).AppendOnce(
            organization,
            publicEvent,
            delivery.IdempotencyKeyFor(nameof(Started)),
            correlationId: context.CorrelationId,
            occurred: context.Occurred,
            subject: PersonSubjects.For(@event.Buyer));

        if (!result.IsSuccess && !result.HasIdempotencyConflicts)
        {
            throw new SeatNotReported(publicEvent.GetType(), organization, context.Namespace, result);
        }
    }
}
