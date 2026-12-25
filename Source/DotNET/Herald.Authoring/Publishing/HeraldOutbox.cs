// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Authoring.Publishing;

/// <summary>
/// Publishes what an operator decided about a product's email to that product, as the public contract events, in the order
/// the decisions were taken.
/// </summary>
/// <remarks>
/// <para>
/// It is the one reactor for every decision, so a template and the removal of it can not be handled in the wrong order by two
/// observers. It is not <c>[OnceOnly]</c>: every decision is forwarded, and each publication carries an idempotency key made
/// from the delivery, so a redelivery or a replay appends nothing a second time.
/// </para>
/// <para>
/// Every decision of a product is appended under one event source, the product, so they share one stream in the outbox and
/// arrive in the order they were taken. Each is addressed to the audience named after the product: no other product receives it.
/// </para>
/// <para>
/// Nothing here calls the product, or anything else: the decisions are the commands' events, and the outbox is Chronicle's.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client, to reach the outbox of the namespace of the event.</param>
/// <param name="logger">The logger.</param>
[Reactor(Id)]
public class HeraldOutbox(IChronicleClient client, ILogger<HeraldOutbox> logger) : IReactor
{
    /// <summary>
    /// The stable identity of the reactor; its position in the event log and its idempotency keys hang on it.
    /// </summary>
    public const string Id = "Cratis.Showrunner.Herald.Authoring.Publishing.HeraldOutbox";

    /// <summary>
    /// Reacts to a template being defined.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task TemplateDefined(EmailTemplateDecided @event, EventContext context, ReactorDelivery delivery) =>
        Publish(PublicEvents.For(@event), context, delivery);

    /// <summary>
    /// Reacts to a template being removed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task TemplateRemoved(EmailTemplateRemovalDecided @event, EventContext context, ReactorDelivery delivery) =>
        Publish(PublicEvents.For(@event), context, delivery);

    /// <summary>
    /// Reacts to the look being set.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task LookSet(EmailLookDecided @event, EventContext context, ReactorDelivery delivery) =>
        Publish(PublicEvents.For(@event), context, delivery);

    /// <summary>
    /// Reacts to the sender being set.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task SenderSet(EmailSenderDecided @event, EventContext context, ReactorDelivery delivery) =>
        Publish(PublicEvents.For(@event), context, delivery);

    /// <summary>
    /// Reacts to an email being requested.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Requested(EmailRequestDecided @event, EventContext context, ReactorDelivery delivery) =>
        Publish(PublicEvents.For(@event), context, delivery);

    async Task Publish(object publicEvent, EventContext context, ReactorDelivery delivery)
    {
        var eventStore = await client.GetEventStore(context.EventStore, context.Namespace);
        using var audience = EventTags.Audience(context.EventSourceId.Value);
        var result = await eventStore.GetEventSequence(EventSequenceId.Outbox).AppendOnce(
            context.EventSourceId,
            publicEvent,
            delivery.IdempotencyKeyFor(nameof(Publish)),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);

        if (result.HasIdempotencyConflicts)
        {
            logger.AlreadyPublishedDifferently(publicEvent.GetType().Name, context.EventSourceId, context.Namespace);
            return;
        }

        if (!result.IsSuccess)
        {
            throw new PublicationRefused(publicEvent.GetType(), context.EventSourceId, context.Namespace, result);
        }
    }
}
