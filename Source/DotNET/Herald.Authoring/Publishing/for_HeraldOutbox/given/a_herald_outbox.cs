// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Cratis.Chronicle.Testing.Events;
using Cratis.Showrunner.Herald.Authoring.given;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.given;

/// <summary>
/// A <see cref="HeraldOutbox"/> publishing the decisions recorded in an in-process event store, where each event is appended
/// to the event log and then delivered to the outbox the way Chronicle would deliver it.
/// </summary>
public class a_herald_outbox : Specification
{
    protected EventStoreForTesting _eventStore;
    protected IChronicleClient _client;
    protected HeraldOutbox _outbox;
    protected IImmutableList<AppendedEvent> _published;

    void Establish()
    {
        _eventStore = new();
        _client = Substitute.For<IChronicleClient>();
        _client.GetEventStore(Arg.Any<EventStoreName>(), Arg.Any<EventStoreNamespaceName?>()).Returns(_eventStore);
        _outbox = new(_client, Substitute.For<ILogger<HeraldOutbox>>());
    }

    void Destroy() => _eventStore.Dispose();

    /// <summary>
    /// Appends events to the product's stream in the event log without delivering them to the outbox.
    /// </summary>
    /// <param name="events">The events.</param>
    /// <returns>An awaitable task.</returns>
    protected async Task Recorded(params object[] events)
    {
        foreach (var @event in events)
        {
            await _eventStore.GetEventSequence(EventSequenceId.Log).Append(Operators.Product, @event);
        }
    }

    /// <summary>
    /// Delivers every event that is already in the event log to the outbox, in order.
    /// </summary>
    /// <returns>An awaitable task.</returns>
    protected async Task DeliverEverything()
    {
        var log = await _eventStore.GetEventSequence(EventSequenceId.Log).GetFromSequenceNumber(EventSequenceNumber.First);
        foreach (var appended in log)
        {
            var delivery = ReactorDelivery.For(HeraldOutbox.Id, EventSequenceId.Log, appended.Context);
            var task = appended.Content switch
            {
                EmailTemplateDecided @event => _outbox.TemplateDefined(@event, appended.Context, delivery),
                EmailTemplateRemovalDecided @event => _outbox.TemplateRemoved(@event, appended.Context, delivery),
                EmailLookDecided @event => _outbox.LookSet(@event, appended.Context, delivery),
                EmailSenderDecided @event => _outbox.SenderSet(@event, appended.Context, delivery),
                EmailRequestDecided @event => _outbox.Requested(@event, appended.Context, delivery),
                _ => Task.CompletedTask
            };
            await task;
        }
    }

    /// <summary>
    /// Reads everything that was published to the products.
    /// </summary>
    /// <returns>An awaitable task.</returns>
    protected async Task ReadPublished() =>
        _published = await _eventStore.GetEventSequence(EventSequenceId.Outbox).GetFromSequenceNumber(EventSequenceNumber.First);
}
#endif
