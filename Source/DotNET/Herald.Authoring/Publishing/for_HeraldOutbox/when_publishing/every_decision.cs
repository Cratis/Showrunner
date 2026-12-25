// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.Herald.Authoring.given;
using Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.given;
using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.when_publishing;

/// <summary>
/// Every decision reaches the product as the public event of its contract, in the order it was taken, in one stream under the
/// product, addressed to the product alone.
/// </summary>
public class every_decision : a_herald_outbox
{
    async Task Because()
    {
        await Recorded(
            new EmailTemplateDecided("production", "invitation", "nb-NO", "Subject", "Preview", "<p>Body</p>", "r1"),
            new EmailLookDecided("production", "#112233", "Footer", "r2"),
            new EmailSenderDecided("production", "Ledger", "no-reply@ledger.example", "help@ledger.example", "r3"),
            new EmailRequestDecided("r4", "production", "invitation", "ada@example.com", "Ada", "nb-NO", new Dictionary<string, string> { ["invitation.link"] = "https://example.com/join" }),
            new EmailTemplateRemovalDecided("production", "invitation", "nb-NO"));
        await DeliverEverything();
        await ReadPublished();
    }

    [Fact]
    void should_publish_them_in_the_order_they_were_taken() =>
        _published.Select(appended => appended.Content.GetType()).ShouldEqual([typeof(EmailTemplateDefined), typeof(EmailLookSet), typeof(EmailSenderSet), typeof(EmailRequested), typeof(EmailTemplateRemoved)]);

    [Fact]
    void should_publish_the_template_with_what_was_decided() =>
        ((EmailTemplateDefined)_published[0].Content).ShouldEqual(new EmailTemplateDefined("production", "invitation", "nb-NO", "Subject", "Preview", "<p>Body</p>", "r1"));

    [Fact]
    void should_publish_the_request_with_the_recipient_and_the_values()
    {
        var requested = (EmailRequested)_published[3].Content;
        (requested.RequestId, requested.Recipient, requested.Values["invitation.link"]).ShouldEqual(("r4", "ada@example.com", "https://example.com/join"));
    }

    [Fact]
    void should_publish_them_in_one_stream_under_the_product() =>
        _published.Select(appended => appended.Context.EventSourceId).Distinct().ShouldEqual([new EventSourceId(Operators.Product)]);

    [Fact]
    void should_address_them_to_the_product_alone() =>
        _published.All(appended => appended.Context.NamedTags.Contains(new NamedTag(WellKnownTags.Audience, Operators.Product))).ShouldBeTrue();
}
#endif
