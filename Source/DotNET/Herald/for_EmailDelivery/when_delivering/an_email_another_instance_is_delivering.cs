// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Sending;

namespace Cratis.Showrunner.Herald.for_EmailDelivery.when_delivering;

public class an_email_another_instance_is_delivering : given.a_queued_email
{
    IReadOnlyList<object> _facts;

    async Task Because()
    {
        await _eventStore.EventLog.Append(Invitation, new EmailAttemptStarted(_id, 1), occurred: _time.GetUtcNow());
        _time.Advance(TimeSpan.FromMinutes(4));
        await _delivery.Deliver(_eventStore, Invitation, _id);
        _facts = await Facts();
    }

    [Fact] void should_not_send_it() => Assert.Equal(0, _transport.Offered);
    [Fact] void should_not_record_an_outcome() => Assert.Empty(_facts.Where(fact => fact is EmailSent or EmailFailed or EmailAttemptFailed));
}
#endif
