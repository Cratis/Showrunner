// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Authoring.Receiving.for_ProductEventTranslator.when_translating;

/// <summary>
/// Every public event a product publishes to its operator becomes one private fact, and nothing else does.
/// </summary>
public class what_a_product_reports : Specification
{
    object? _declared;
    object? _refused;
    object? _sent;
    object? _failed;
    object? _bounced;
    object? _another;

    void Because()
    {
        var id = Guid.NewGuid();
        _declared = ProductEventTranslator.PrivateFactOf(new EmailKindsDeclared("production", [], "#2563eb", "Footer", "Ledger"));
        _refused = ProductEventTranslator.PrivateFactOf(new EmailRefused("r1", "template", "invitation", "No such kind"));
        _sent = ProductEventTranslator.PrivateFactOf(new EmailDeliveryReportedSent(id, "invitation", "en", 1, "r1"));
        _failed = ProductEventTranslator.PrivateFactOf(new EmailDeliveryReportedFailed(id, "invitation", "en", 3, "Mail server down", "r1"));
        _bounced = ProductEventTranslator.PrivateFactOf(new EmailDeliveryReportedBounced(id, "invitation", "Mailbox full", "r1"));
        _another = ProductEventTranslator.PrivateFactOf(new EmailLookSet("production", "#112233", "Footer", "r1"));
    }

    [Fact] void should_record_a_declaration() => _declared.ShouldBeOfExactType<ProductDeclaredEmailKinds>();

    [Fact] void should_record_a_refusal() => _refused.ShouldEqual(new ProductRefusedEmailDecision("r1", "template", "invitation", "No such kind"));

    [Fact] void should_record_that_it_was_sent() => ((ProductReportedEmailOutcome)_sent!).Outcome.ShouldEqual("sent");

    [Fact] void should_record_that_it_failed_with_the_reason() => ((ProductReportedEmailOutcome)_failed!).ShouldMatch(outcome => outcome.Outcome == "failed" && outcome.Reason == "Mail server down" && outcome.Attempts == 3);

    [Fact] void should_record_that_it_bounced() => ((ProductReportedEmailOutcome)_bounced!).ShouldMatch(outcome => outcome.Outcome == "bounced" && outcome.Reason == "Mailbox full");

    [Fact] void should_record_nothing_for_an_event_that_is_not_one_a_product_reports() => _another.ShouldBeNull();
}
#endif
