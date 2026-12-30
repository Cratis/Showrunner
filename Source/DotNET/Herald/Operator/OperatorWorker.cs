// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventStoreSubscriptions;
using Cratis.Chronicle.Reactors;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Sending;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Herald's operator work, every <see cref="HeraldOptions.PollingInterval"/> from the start of the host: subscribes to the
/// operator's outbox and observes what arrives, brings the overrides up to date from what was recorded, declares the email kinds
/// and publishes the outcomes. It does nothing when no operator is configured.
/// </summary>
/// <param name="client">The Chronicle client.</param>
/// <param name="eventStores">The <see cref="HeraldEventStore"/> naming the application's event store.</param>
/// <param name="options">The <see cref="HeraldOptions"/>.</param>
/// <param name="declaration">The <see cref="OperatorDeclaration"/>.</param>
/// <param name="inbox">The <see cref="OperatorInbox"/>.</param>
/// <param name="outcomes">The <see cref="OperatorOutcomes"/>.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
public class OperatorWorker(
    IChronicleClient client,
    HeraldEventStore eventStores,
    IOptions<HeraldOptions> options,
    OperatorDeclaration declaration,
    OperatorInbox inbox,
    OperatorOutcomes outcomes,
    TimeProvider time,
    ILogger<OperatorWorker> logger) : BackgroundService
{
    readonly HashSet<EventStoreName> _observed = [];

    /// <summary>
    /// Gets the identity of the inbox reactor for an operator store; its position in the inbox hangs on it.
    /// </summary>
    /// <param name="operatorStore">The operator's event store.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId InboxFor(EventStoreName operatorStore) => new($"Cratis.Showrunner.Herald.Operator.OperatorInbox.{operatorStore.Value}");

    /// <summary>
    /// Gets the identity of the subscription to an operator store.
    /// </summary>
    /// <param name="operatorStore">The operator's event store.</param>
    /// <returns>The subscription id.</returns>
    public static EventStoreSubscriptionId SubscriptionFor(EventStoreName operatorStore) => new($"herald-{operatorStore.Value}");

    /// <summary>
    /// Runs one round of the operator work.
    /// </summary>
    /// <param name="cancellationToken">Stops the round when the host shuts down.</param>
    /// <returns>An awaitable task.</returns>
    public async Task RunOnce(CancellationToken cancellationToken = default)
    {
        var settings = options.Value.Operator;
        if (!settings.Reports && !settings.Listens)
        {
            return;
        }

        var eventStore = await client.GetEventStore(eventStores.Name, options.Value.Namespace).WaitAsync(cancellationToken);
        if (settings.Listens)
        {
            await Listen(eventStore);
            await inbox.Refresh(eventStore);
        }

        if (settings.Reports)
        {
            await outcomes.Observe(eventStore);
            await declaration.Report(eventStore);
        }
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnce(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.RoundFailed(exception.GetType().Name);
            }

            try
            {
                await Task.Delay(options.Value.PollingInterval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    async Task Listen(IEventStore eventStore)
    {
        var settings = options.Value.Operator;
        foreach (var operatorStore in settings.OperatorStores)
        {
            if (!_observed.Add(operatorStore))
            {
                continue;
            }

            try
            {
                await eventStore.Reactors.Register(
                    InboxFor(operatorStore),
                    reactor => reactor
                        .OnEventSequence(OperatorInbox.SequenceFor(operatorStore))
                        .NotReplayable()
                        .On<EmailTemplateDefined>((@event, context) => inbox.Receive(@event, context))
                        .On<EmailTemplateRemoved>((@event, context) => inbox.Receive(@event, context))
                        .On<EmailLookSet>((@event, context) => inbox.Receive(@event, context))
                        .On<EmailSenderSet>((@event, context) => inbox.Receive(@event, context))
                        .On<EmailServerSet>((@event, context) => inbox.Receive(@event, context))
                        .On<EmailRequested>((@event, context) => inbox.Receive(@event, context)));

                await eventStore.Subscriptions.Subscribe(
                    SubscriptionFor(operatorStore),
                    operatorStore.Value,
                    subscription =>
                    {
                        foreach (var eventType in OperatorInbox.PublicEvents)
                        {
                            subscription.WithEventType(eventStore.EventTypes.GetEventTypeFor(eventType).Id);
                        }

                        subscription.ForAudience(settings.ReadAudience);
                    });
            }
            catch
            {
                _observed.Remove(operatorStore);
                throw;
            }
        }
    }
}
