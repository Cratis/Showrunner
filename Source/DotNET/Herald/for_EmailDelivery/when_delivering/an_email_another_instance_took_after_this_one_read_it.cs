// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.Herald.Sending;

namespace Cratis.Showrunner.Herald.for_EmailDelivery.when_delivering;

// Two instances of the application read the history of the same email before either took the attempt, as two replicas
// polling the queue at the same moment do.
public class an_email_another_instance_took_after_this_one_read_it : given.a_queued_email
{
    IReadOnlyList<object> _facts;

    async Task Because()
    {
        var store = Substitute.For<IEventStore>();
        store.EventLog.Returns(given.EventLogReadBarrier.Over(_eventStore.EventLog, readers: 2));
        store.EventTypes.Returns(_eventStore.EventTypes);

        await Task.WhenAll(
            Task.Run(() => _delivery.Deliver(store, Invitation, _id)),
            Task.Run(() => _delivery.Deliver(store, Invitation, _id)));
        _facts = await Facts();
    }

    [Fact] void should_send_it_once() => Assert.Single(_transport.Accepted);
    [Fact] void should_record_one_attempt() => Assert.Single(_facts.OfType<EmailAttemptStarted>());
    [Fact] void should_record_that_it_was_sent_once() => Assert.Single(_facts.OfType<EmailSent>());
}
#endif
