// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventStoreSubscriptions;
using Cratis.Chronicle.Reactors;
using Cratis.DependencyInjection;
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Receiving;

/// <summary>
/// Subscribes the application to the outbox of every operator, and observes the inbox the operator's events arrive in.
/// </summary>
/// <param name="translator">The <see cref="OperatorEventTranslator"/>.</param>
/// <param name="options">The <see cref="BoxOfficeOptions"/>.</param>
[Singleton]
public class OperatorSubscriptions(OperatorEventTranslator translator, IOptions<BoxOfficeOptions> options)
{
    readonly Dictionary<IEventStore, HashSet<EventStoreName>> _served = [with(ReferenceEqualityComparer.Instance)];
    readonly HashSet<EventStoreName> _subscribed = [];
    readonly Lock _lock = new();

    /// <summary>
    /// Gets the identity of the translator for an operator store; its position in the inbox hangs on it.
    /// </summary>
    /// <param name="operatorStore">The operator store.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId TranslatorFor(EventStoreName operatorStore) => new($"Cratis.Showrunner.BoxOffice.Receiving.OperatorEventTranslator.{operatorStore.Value}");

    /// <summary>
    /// Gets the identity of the subscription to an operator store. It carries a prefix of its own: a subscription is
    /// identified by its id alone, so one named for the store would be replaced by - and replace - any other subscription
    /// the application keeps to the same store, such as the Usher desk subscription.
    /// </summary>
    /// <param name="operatorStore">The operator store.</param>
    /// <returns>The subscription id.</returns>
    public static EventStoreSubscriptionId SubscriptionFor(EventStoreName operatorStore) => new($"boxoffice-{operatorStore.Value}");

    /// <summary>
    /// Gets the inbox the events of an operator store arrive in.
    /// </summary>
    /// <param name="operatorStore">The operator store.</param>
    /// <returns>The inbox.</returns>
    public static EventSequenceId InboxFor(EventStoreName operatorStore) => new($"{EventSequenceId.InboxPrefix}{operatorStore.Value}");

    /// <summary>
    /// Narrows a subscription to the events an operator addresses to the product, when the product has an audience.
    /// </summary>
    /// <param name="subscription">The subscription being defined.</param>
    /// <param name="productAudience">The product's audience; <see langword="null" /> or blank leaves the subscription unfiltered.</param>
    public static void FilterByAudience(IEventStoreSubscriptionBuilder subscription, string? productAudience)
    {
        // Every contract event is addressed, so an unfiltered subscription would receive what is meant for others.
        ArgumentException.ThrowIfNullOrWhiteSpace(productAudience);
        subscription.ForAudience(productAudience);
    }

    /// <summary>
    /// Observes the inbox of every operator store in a namespace, unless it already does.
    /// </summary>
    /// <param name="eventStore">The event store of the namespace.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Observe(IEventStore eventStore)
    {
        foreach (var operatorStore in options.Value.OperatorStores)
        {
            lock (_lock)
            {
                if (_served.TryGetValue(eventStore, out var served) && served.Contains(operatorStore))
                {
                    continue;
                }
            }

            await eventStore.Reactors.Register(TranslatorFor(operatorStore), reactor => Translate(reactor, operatorStore));

            lock (_lock)
            {
                if (!_served.TryGetValue(eventStore, out var served))
                {
                    served = [];
                    _served[eventStore] = served;
                }

                served.Add(operatorStore);
            }
        }
    }

    /// <summary>
    /// Subscribes the application's event store to the outbox of every operator store, unless it already did.
    /// </summary>
    /// <param name="eventStore">The application's event store; a subscription covers all of its namespaces.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Subscribe(IEventStore eventStore)
    {
        foreach (var operatorStore in options.Value.OperatorStores)
        {
            lock (_lock)
            {
                if (_subscribed.Contains(operatorStore))
                {
                    continue;
                }
            }

            await eventStore.Subscriptions.Subscribe(
                SubscriptionFor(operatorStore),
                operatorStore.Value,
                subscription =>
                {
                    foreach (var eventType in OperatorDecisions.All)
                    {
                        subscription.WithEventType(eventStore.EventTypes.GetEventTypeFor(eventType).Id);
                    }

                    FilterByAudience(subscription, options.Value.ProductAudience);
                });

            lock (_lock)
            {
                _subscribed.Add(operatorStore);
            }
        }
    }

    void Translate(IReactorBuilder reactor, EventStoreName operatorStore) => reactor
        .OnEventSequence(InboxFor(operatorStore))
        .NotReplayable()
        .On<TrialOpened>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<TrialEndMoved>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<TrialClosed>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<SeatCapacitySet>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<ModuleGranted>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<ModuleTrialGranted>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<ModulePreviewOpened>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<ModuleRevoked>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<AllowanceSet>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<TenantSuspended>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<TenantReinstated>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<CheckoutOpened>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<CheckoutRefused>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<OfferPublished>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience))
        .On<OfferWithdrawn>((@event, context) => translator.Translate(@event, context, operatorStore, options.Value.ProductAudience));
}
