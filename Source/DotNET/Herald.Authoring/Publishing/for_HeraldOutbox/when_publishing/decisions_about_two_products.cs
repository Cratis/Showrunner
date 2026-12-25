// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.given;

namespace Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.when_publishing;

/// <summary>
/// A decision about a product is addressed to that product only, so another product never receives it.
/// </summary>
public class decisions_about_two_products : a_herald_outbox
{
    async Task Because()
    {
        await _eventStore.GetEventSequence(EventSequenceId.Log).Append("ledger", new EmailLookDecided("production", "#112233", "Ledger", "r1"));
        await _eventStore.GetEventSequence(EventSequenceId.Log).Append("atlas", new EmailLookDecided("production", "#445566", "Atlas", "r2"));
        await DeliverEverything();
        await ReadPublished();
    }

    [Fact]
    void should_address_each_decision_to_its_own_product() =>
        _published.Select(appended => (appended.Context.EventSourceId.Value, appended.Context.NamedTags.Single(tag => tag.Name == WellKnownTags.Audience).Value))
            .ShouldEqual([("ledger", "ledger"), ("atlas", "atlas")]);
}
#endif
