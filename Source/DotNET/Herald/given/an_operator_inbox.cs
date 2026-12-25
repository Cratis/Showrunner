// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Execution;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Operator;
using Cratis.Showrunner.Herald.Rendering;
using Cratis.Showrunner.Herald.Sending;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.given;

/// <summary>
/// An operator inbox over an event store that is not running a kernel, for a product that lets the operator request
/// the <c>invitation</c> email.
/// </summary>
public class an_operator_inbox : an_emails_service
{
    protected OperatorInbox _inbox;
    protected OperatorOverrides _overrides;
    protected TemplateStore _templates;
    protected IChronicleClient _client;

    protected static EventContext ContextOf(EventSourceId source) => EventContext.From(
        "Direct",
        EventStoreNamespaceName.Default,
        EventType.Unknown,
        EventSourceType.Default,
        source,
        EventStreamType.All,
        EventStreamId.Default,
        0,
        CorrelationId.New(),
        DateTimeOffset.UtcNow);

    protected async Task<IReadOnlyList<object>> Outbox()
    {
        var appended = await _eventStore.GetEventSequence(EventSequenceId.Outbox).GetFromSequenceNumber(EventSequenceNumber.First);
        return [.. appended.Select(item => item.Content)];
    }

    protected async Task<IReadOnlyList<object>> Log()
    {
        var appended = await _eventStore.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
        return [.. appended.Select(item => item.Content)];
    }

    void Establish()
    {
        _options.Operator.Product = "ledger";
        _options.Operator.OperatorAudience = "operator";
        _options.Operator.OperatorStores = ["Direct"];
        _options.Operator.RequestableKinds = ["invitation"];

        _client = Substitute.For<IChronicleClient>();
        _client.GetEventStore(Arg.Any<EventStoreName>(), Arg.Any<EventStoreNamespaceName?>()).Returns(_eventStore);
        var wrapped = Options.Create(_options);
        _overrides = new();
        _templates = new(wrapped, _overrides);
        var renderer = new EmailRenderer(_templates, new EmailImages(wrapped), wrapped, _overrides);
        var chronicle = Options.Create(new ChronicleClientOptions());
        var emails = new Sending.Emails(_client, chronicle, wrapped, renderer, TimeProvider.System);
        _inbox = new(_client, HeraldEventStore.ForClientOptions(chronicle, wrapped), wrapped, _templates, renderer, emails, _overrides, Microsoft.Extensions.Logging.Abstractions.NullLogger<OperatorInbox>.Instance);
    }
}
#endif
