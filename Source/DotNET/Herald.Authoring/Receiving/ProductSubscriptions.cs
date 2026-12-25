// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventStoreSubscriptions;
using Cratis.Chronicle.Reactors;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Authoring.Receiving;

/// <summary>
/// Connects the operator to each configured product: subscribes the operator's event store to the product's outbox, and
/// observes the <c>inbox-{product store}</c> sequence those events arrive in with a <see cref="ProductEventTranslator"/>.
/// </summary>
/// <remarks>
/// The subscription is explicit, one per product store, and narrowed to the operator's audience so it receives only what the
/// product addressed to it. Subscribing again with the same id keeps the existing subscription, so it is safe on every start.
/// An observer runs per namespace, so the translator is registered in every namespace the operator has. The translator is not
/// replayable: replaying an inbox would only translate events already recorded.
/// </remarks>
/// <param name="translator">The translator that records each event from a product.</param>
/// <param name="options">The <see cref="HeraldAuthoringOptions"/>, which name the product stores.</param>
[Singleton]
public class ProductSubscriptions(ProductEventTranslator translator, IOptions<HeraldAuthoringOptions> options)
{
    readonly Dictionary<IEventStore, HashSet<EventStoreName>> _served = [with(ReferenceEqualityComparer.Instance)];
    readonly HashSet<EventStoreName> _subscribed = [];
    readonly Lock _lock = new();

    /// <summary>
    /// Gets the identity of the translator for a product store; its position in the inbox hangs on it.
    /// </summary>
    /// <param name="productStore">The product's event store.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId TranslatorFor(EventStoreName productStore) => new($"Cratis.Showrunner.Herald.Authoring.Receiving.ProductEventTranslator.{productStore.Value}");

    /// <summary>
    /// Gets the inbox the events of a product store arrive in.
    /// </summary>
    /// <param name="productStore">The product's event store.</param>
    /// <returns>The inbox.</returns>
    public static EventSequenceId InboxFor(EventStoreName productStore) => new($"{EventSequenceId.InboxPrefix}{productStore.Value}");

    /// <summary>
    /// Gets the identity of the subscription to a product store.
    /// </summary>
    /// <param name="productStore">The product's event store.</param>
    /// <returns>The subscription id.</returns>
    public static EventStoreSubscriptionId SubscriptionFor(EventStoreName productStore) => new($"herald-authoring-{productStore.Value}");

    /// <summary>
    /// Narrows a subscription to the events addressed to the operator.
    /// </summary>
    /// <param name="subscription">The subscription being defined.</param>
    /// <param name="audience">The operator's audience; it is required.</param>
    public static void FilterByAudience(IEventStoreSubscriptionBuilder subscription, string? audience)
    {
        // Every contract event is addressed, so an unfiltered subscription would receive what is meant for others.
        ArgumentException.ThrowIfNullOrWhiteSpace(audience);
        subscription.ForAudience(audience);
    }

    /// <summary>
    /// Observes the inbox of every product store in a namespace, unless it already does.
    /// </summary>
    /// <param name="eventStore">The event store of the namespace.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Observe(IEventStore eventStore)
    {
        foreach (var productStore in options.Value.ProductStores)
        {
            lock (_lock)
            {
                if (_served.TryGetValue(eventStore, out var served) && served.Contains(productStore))
                {
                    continue;
                }
            }

            await eventStore.Reactors.Register(TranslatorFor(productStore), reactor => Translate(reactor, productStore));

            lock (_lock)
            {
                if (!_served.TryGetValue(eventStore, out var served))
                {
                    served = [];
                    _served[eventStore] = served;
                }

                served.Add(productStore);
            }
        }
    }

    /// <summary>
    /// Subscribes the operator's event store to the outbox of every product store, unless it already did.
    /// </summary>
    /// <param name="eventStore">The operator's event store; a subscription covers all of its namespaces.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Subscribe(IEventStore eventStore)
    {
        foreach (var productStore in options.Value.ProductStores)
        {
            lock (_lock)
            {
                if (_subscribed.Contains(productStore))
                {
                    continue;
                }
            }

            await eventStore.Subscriptions.Subscribe(
                SubscriptionFor(productStore),
                productStore.Value,
                subscription =>
                {
                    foreach (var eventType in ProductEventTranslator.FromProduct)
                    {
                        subscription.WithEventType(eventStore.EventTypes.GetEventTypeFor(eventType).Id);
                    }

                    FilterByAudience(subscription, options.Value.Audience);
                });

            lock (_lock)
            {
                _subscribed.Add(productStore);
            }
        }
    }

    void Translate(IReactorBuilder reactor, EventStoreName productStore) => reactor
        .OnEventSequence(InboxFor(productStore))
        .NotReplayable()
        .On<EmailKindsDeclared>((@event, context) => translator.Translate(@event, context, productStore))
        .On<EmailRefused>((@event, context) => translator.Translate(@event, context, productStore))
        .On<EmailDeliveryReportedSent>((@event, context) => translator.Translate(@event, context, productStore))
        .On<EmailDeliveryReportedFailed>((@event, context) => translator.Translate(@event, context, productStore))
        .On<EmailDeliveryReportedBounced>((@event, context) => translator.Translate(@event, context, productStore));
}
