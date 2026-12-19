// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Sending;

namespace Cratis.Showrunner.Herald.for_EmailDelivery.when_delivering;

// The instance that took the first attempt stopped before it recorded an outcome.
public class an_email_whose_attempt_was_abandoned : given.a_queued_email
{
    IReadOnlyList<object> _facts;

    async Task Because()
    {
        await _eventStore.EventLog.Append(Invitation, new EmailAttemptStarted(_id, 1), occurred: _time.GetUtcNow());
        _time.Advance(TimeSpan.FromMinutes(5));
        await _delivery.Deliver(_eventStore, Invitation, _id);
        _facts = await Facts();
    }

    [Fact] void should_send_it() => Assert.Single(_transport.Accepted);
    [Fact] void should_take_the_next_attempt() => Assert.Equal(2, _facts.OfType<EmailAttemptStarted>().Last().Attempt);
    [Fact] void should_record_that_it_was_sent_on_that_attempt() => Assert.Equal(2, _facts.OfType<EmailSent>().Single().Attempts);
}
#endif
