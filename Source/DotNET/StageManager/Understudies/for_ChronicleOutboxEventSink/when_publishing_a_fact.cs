// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink.given;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink;

public class when_publishing_a_fact : a_sink
{
    void Establish() => _cluster.AddSecret(UnderstudySamples.Production(false).Status.ConnectionSecretName, "connectionString", "chronicle://secret");

    async Task Because() => await _sink.PublishAsync(_understudy, _fact, CancellationToken.None);

    [Fact] void should_open_the_outbox_of_the_event_store_it_was_told() => _outboxes.Opened.Select(opened => (opened.EventStore, opened.Namespace)).ShouldContainOnly([("Studio", "Default")]);
    [Fact] void should_append_the_fact() => _outboxes.Appended.Single().Payload.ShouldEqual(_fact.Payload);
    [Fact] void should_recognize_the_fact_by_its_id() => _outboxes.Appended.Single().Key.ShouldEqual(_fact.Id);
    [Fact] void should_address_it_to_the_audience() => _outboxes.Appended.Single().Audience.ShouldEqual("direct");
}
#endif
