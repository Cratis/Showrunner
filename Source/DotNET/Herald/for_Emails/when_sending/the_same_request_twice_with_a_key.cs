// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Sending;

namespace Cratis.Showrunner.Herald.for_Emails.when_sending;

public class the_same_request_twice_with_a_key : given.an_emails_service
{
    IReadOnlyList<object> _facts;

    async Task Because()
    {
        await _emails.Send(new EmailRequest("invitation", Invitation, "grace@example.com", InvitationValues) { IdempotencyKey = "once" });
        await _emails.Send(new EmailRequest("invitation", Invitation, "grace@example.com", InvitationValues) { IdempotencyKey = "once" });
        await _emails.Send(new EmailRequest("invitation", Invitation, "grace@example.com", InvitationValues) { IdempotencyKey = "another" });
        _facts = await Facts();
    }

    [Fact] void should_queue_one_email_for_each_key() => Assert.Equal(2, _facts.Count);
}
#endif
