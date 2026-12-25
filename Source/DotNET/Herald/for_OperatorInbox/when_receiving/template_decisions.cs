// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Operator;

namespace Cratis.Showrunner.Herald.for_OperatorInbox.when_receiving;

public class template_decisions : given.an_operator_inbox
{
    IReadOnlyList<object> _outbox;
    TemplateOverride _kept;
    EmailLookOptions _look;

    async Task Because()
    {
        var operatorInbox = _eventStore.GetEventSequence(OperatorInbox.SequenceFor("Direct"));
        var context = ContextOf("ledger");
        using var audience = EventTags.Audience("ledger");

        // What the operator sent is recorded in the inbox before the product is told about it.
        var good = new EmailTemplateDefined("production", "invitation", "en", "Operator subject for {{inviter.name}}", string.Empty, "<p>{{invitation.link}}</p>", "request-a");
        await operatorInbox.Append("ledger", good);
        await _inbox.Receive(good, context);

        var bad = new EmailTemplateDefined("production", "invitation", "en", "Operator", string.Empty, "<p>{{nothing.declared}}</p>", "request-b");
        await operatorInbox.Append("ledger", bad);
        await _inbox.Receive(bad, context);

        var look = new EmailLookSet("production", "#112233", "Operator footer", "request-c");
        await operatorInbox.Append("ledger", look);
        await _inbox.Receive(look, context);

        var badLook = new EmailLookSet("production", "blue", "Footer", "request-d");
        await operatorInbox.Append("ledger", badLook);
        await _inbox.Receive(badLook, context);

        // A restart: what is held in memory is gone, and what was recorded brings it back.
        _overrides.Replace(OperatorDecisions.None);
        await _inbox.Refresh(_eventStore);

        _outbox = await Outbox();
        _kept = _overrides.Template("invitation", "en")!;
        _look = _overrides.Look!;
    }

    [Fact] void should_keep_the_template_that_follows_the_rules() => _kept.Subject.ShouldEqual("Operator subject for {{inviter.name}}");
    [Fact] void should_leave_the_previous_template_in_force_when_one_is_refused() => _kept.Body.ShouldEqual("<p>{{invitation.link}}</p>");
    [Fact] void should_report_the_refused_template() => _outbox.OfType<EmailRefused>().Single(refused => refused.RequestId == "request-b").Subject.ShouldEqual("template");
    [Fact] void should_report_the_refused_look() => _outbox.OfType<EmailRefused>().Any(refused => refused.RequestId == "request-d" && refused.Subject == "look").ShouldBeTrue();
    [Fact] void should_keep_the_look_that_is_valid_after_a_restart() => _look.BrandColor.ShouldEqual("#112233");
}
#endif
