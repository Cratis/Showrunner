// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Authoring.Receiving;

/// <summary>
/// Records what a product reported: turns a public event it published into the matching private fact and appends it to the
/// event log of the namespace it arrived in, under the product's event source.
/// </summary>
/// <remarks>
/// Chronicle's forwarder delivers an event at least once, so the same event can arrive in the inbox twice, and the translator
/// can be handed the same inbox event again after a failure. The private fact is appended with an idempotency key derived from
/// the event itself - the product's store, the event source, the event type, when it occurred, its correlation id and its
/// content - so every copy of the same event yields one private fact.
/// </remarks>
/// <param name="client">The Chronicle client, to reach the event log of the namespace.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class ProductEventTranslator(IChronicleClient client, ILogger<ProductEventTranslator> logger)
{
    /// <summary>
    /// Gets the public events a product publishes to its operator.
    /// </summary>
    public static IReadOnlyList<Type> FromProduct { get; } =
    [
        typeof(EmailKindsDeclared),
        typeof(EmailRefused),
        typeof(EmailDeliveryReportedSent),
        typeof(EmailDeliveryReportedFailed),
        typeof(EmailDeliveryReportedBounced)
    ];

    /// <summary>
    /// Maps a public event of a product to the private fact that records it.
    /// </summary>
    /// <param name="productEvent">The public event.</param>
    /// <returns>The private fact, or <see langword="null"/> when the event is not one a product publishes to its operator.</returns>
    public static object? PrivateFactOf(object productEvent) => productEvent switch
    {
        EmailKindsDeclared e => new ProductDeclaredEmailKinds(e.Environment, e.Kinds, e.BrandColor, e.Footer, e.SenderName),
        EmailRefused e => new ProductRefusedEmailDecision(e.RequestId, e.Subject, e.Kind, e.Reason),
        EmailDeliveryReportedSent e => new ProductReportedEmailOutcome(e.EmailId, "sent", e.Kind, e.Language, e.Attempts, string.Empty, e.RequestId),
        EmailDeliveryReportedFailed e => new ProductReportedEmailOutcome(e.EmailId, "failed", e.Kind, e.Language, e.Attempts, e.Reason, e.RequestId),
        EmailDeliveryReportedBounced e => new ProductReportedEmailOutcome(e.EmailId, "bounced", e.Kind, string.Empty, 0, e.Reason, e.RequestId),
        _ => null
    };

    /// <summary>
    /// Derives the idempotency key of an event from a product: the same for every copy of the event the forwarder delivers.
    /// </summary>
    /// <param name="productEvent">The public event the product published.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="productStore">The event store of the product.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey KeyFor(object productEvent, EventContext context, EventStoreName productStore)
    {
        var identity = string.Join(
            '\n',
            productStore.Value,
            context.EventSourceId.Value,
            productEvent.GetType().FullName,
            context.Occurred.UtcTicks.ToString(CultureInfo.InvariantCulture),
            context.CorrelationId.Value.ToString("D"),
            JsonSerializer.Serialize(productEvent, productEvent.GetType()));
        return new($"herald-product-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))}");
    }

    /// <summary>
    /// Translates and records one event from a product.
    /// </summary>
    /// <param name="productEvent">The public event the product published.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="productStore">The event store of the product.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="ProductFactNotRecorded">The event log refused the private fact.</exception>
    public async Task Translate(object productEvent, EventContext context, EventStoreName productStore)
    {
        if (PrivateFactOf(productEvent) is not { } fact)
        {
            logger.NotAnEventFromTheProduct(productEvent.GetType().Name, productStore);
            return;
        }

        var eventStore = await client.GetEventStore(context.EventStore, context.Namespace);
        var result = await eventStore.EventLog.AppendOnce(
            context.EventSourceId,
            fact,
            KeyFor(productEvent, context, productStore),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);

        if (result.WasAlreadyAppended)
        {
            logger.AlreadyRecorded(productEvent.GetType().Name, context.EventSourceId, productStore);
            return;
        }

        if (!result.IsSuccess)
        {
            throw new ProductFactNotRecorded(fact.GetType(), context.EventSourceId, context.Namespace, result);
        }
    }
}
