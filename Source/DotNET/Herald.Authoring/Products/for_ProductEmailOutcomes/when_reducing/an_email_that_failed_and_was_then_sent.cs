// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Events;

namespace Cratis.Showrunner.Herald.Authoring.Products.for_ProductEmailOutcomes.when_reducing;

/// <summary>
/// An email ends in one outcome: the later report replaces the earlier one.
/// </summary>
public class an_email_that_failed_and_was_then_sent : Specification
{
    ProductEmailOutcomes _state;

    void Because()
    {
        var context = EventContext.Empty with { EventSourceId = "ledger" };
        var id = Guid.NewGuid();
        _state = ProductEmailOutcomes.Reduce(new ProductReportedEmailOutcome(id, "failed", "invitation", "en", 3, "Mail server down", "r1"), null, context);
        _state = ProductEmailOutcomes.Reduce(new ProductReportedEmailOutcome(id, "sent", "invitation", "en", 4, string.Empty, "r1"), _state, context);
    }

    [Fact] void should_hold_one_outcome() => _state.Outcomes.Count().ShouldEqual(1);

    [Fact] void should_hold_that_it_was_sent() => _state.Outcomes.Single().Outcome.ShouldEqual("sent");
}
#endif
