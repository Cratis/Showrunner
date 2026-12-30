// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Operator;

namespace Cratis.Showrunner.Herald.for_OperatorInbox.when_receiving;

public class server_decisions : given.an_operator_inbox
{
    IReadOnlyList<object> _outbox;
    SmtpOptions _kept;

    async Task Because()
    {
        var operatorInbox = _eventStore.GetEventSequence(OperatorInbox.SequenceFor("Direct"));
        var context = ContextOf("ledger");
        using var audience = EventTags.Audience("ledger");

        var good = new EmailServerSet("production", "smtp.example.test", 465, "Tls", "mailer", "secret-password", "request-a");
        await operatorInbox.Append("ledger", good);
        await _inbox.Receive(good, context);

        var noHost = new EmailServerSet("production", " ", 587, "StartTls", string.Empty, string.Empty, "request-b");
        await operatorInbox.Append("ledger", noHost);
        await _inbox.Receive(noHost, context);

        var badPort = new EmailServerSet("production", "smtp.other.test", 70000, "StartTls", string.Empty, string.Empty, "request-c");
        await operatorInbox.Append("ledger", badPort);
        await _inbox.Receive(badPort, context);

        var badSecurity = new EmailServerSet("production", "smtp.other.test", 25, "Sometimes", string.Empty, string.Empty, "request-d");
        await operatorInbox.Append("ledger", badSecurity);
        await _inbox.Receive(badSecurity, context);

        // A restart: what is held in memory is gone, and what was recorded brings it back.
        _overrides.Replace(OperatorDecisions.None);
        await _inbox.Refresh(_eventStore);

        _outbox = await Outbox();
        _kept = _overrides.Server!;
    }

    [Fact] void should_use_the_server_the_operator_set() => _kept.ToString().ShouldEqual("smtp.example.test:465 (Tls)");
    [Fact] void should_keep_the_credentials_of_the_server() => (_kept.UserName, _kept.Password).ShouldEqual(("mailer", "secret-password"));
    [Fact] void should_refuse_a_server_without_a_host() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-b" && refused.Subject == "server").ShouldBeTrue();
    [Fact] void should_refuse_a_port_that_is_not_one() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-c").ShouldBeTrue();
    [Fact] void should_refuse_a_security_it_does_not_know() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-d").ShouldBeTrue();
    [Fact] void should_keep_the_previous_server_when_one_is_refused() => _kept.Host.ShouldEqual("smtp.example.test");
    [Fact] void should_not_put_the_password_in_what_it_tells_the_operator() => _outbox.OfType<EmailRefused>().Any(refused => refused.Reason.Contains("secret-password", StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
