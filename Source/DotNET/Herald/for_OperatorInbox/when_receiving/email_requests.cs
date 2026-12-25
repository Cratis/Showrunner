// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Operator;
using Cratis.Showrunner.Herald.Sending;

namespace Cratis.Showrunner.Herald.for_OperatorInbox.when_receiving;

public class email_requests : given.an_operator_inbox
{
    static readonly IReadOnlyDictionary<string, string> Valid = new Dictionary<string, string>
    {
        ["invitation.link"] = "https://ledger.example.com/join?token=abc",
        ["inviter.name"] = "Ada",
        ["product.name"] = "Ledger"
    };

    IReadOnlyList<object> _log;
    IReadOnlyList<object> _outbox;
    int _queuedForTheSameRequest;

    async Task Because()
    {
        var context = ContextOf("operator-organization");
        await _inbox.Receive(new EmailRequested("request-1", "production", "invitation", "jane@example.com", "Jane", "en", Valid), context);
        await _inbox.Receive(new EmailRequested("request-1", "production", "invitation", "jane@example.com", "Jane", "en", Valid), context);
        await _inbox.Receive(new EmailRequested("request-2", "production", "alarm", "jane@example.com", "Jane", string.Empty, Valid), context);
        await _inbox.Receive(new EmailRequested("request-3", "production", "invitation", "jane@example.com", "Jane", "en", new Dictionary<string, string>()), context);
        await _inbox.Receive(new EmailRequested("request-4", "production", "invitation", "not an address", string.Empty, "en", Valid), context);
        await _inbox.Receive(new EmailRequested("request-5", "staging", "invitation", "jane@example.com", "Jane", "en", Valid), context);
        _log = await Log();
        _outbox = await Outbox();
        _queuedForTheSameRequest = (await _eventStore.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, OperatorInbox.AboutRequest("request-1"))).Count(item => item.Content is EmailQueued);
    }

    [Fact] void should_queue_a_requested_email_once_however_often_it_is_delivered() => _queuedForTheSameRequest.ShouldEqual(1);
    [Fact] void should_queue_nothing_else() => _log.OfType<EmailQueued>().Count().ShouldEqual(1);
    [Fact] void should_refuse_a_kind_the_product_does_not_allow() => _outbox.OfType<EmailRefused>().Single(refused => refused.RequestId == "request-2").Reason.ShouldContain("alarm");
    [Fact] void should_refuse_a_request_with_a_missing_required_value() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-3").ShouldBeTrue();
    [Fact] void should_refuse_a_request_for_an_address_that_is_not_one() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-4").ShouldBeTrue();
    [Fact] void should_ignore_a_request_for_another_environment() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-5").ShouldBeFalse();
    [Fact] void should_not_leak_a_recipient_in_what_it_publishes() => _outbox.OfType<EmailRefused>().Any(refused => refused.Reason.Contains("jane@example.com")).ShouldBeFalse();
}
#endif
