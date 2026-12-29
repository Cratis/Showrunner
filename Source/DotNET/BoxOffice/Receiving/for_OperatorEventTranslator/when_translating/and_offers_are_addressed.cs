// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing.Events;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;
using Cratis.Showrunner.BoxOffice.Receiving.for_OperatorEventTranslator.given;

namespace Cratis.Showrunner.BoxOffice.Receiving.for_OperatorEventTranslator.when_translating;

public class and_offers_are_addressed : an_operator_event_translator
{
    readonly OfferId _offerId = OfferId.New();
    string[] _names;

    protected override IEventStore CreateInbox() => new EventStoreForTesting();

    async Task Because()
    {
        await Publish("Own", 0, "ledger");
        await Publish("Other", 1, "studio");
        await Publish("Unaddressed", 2);
        _recorded = await _inbox.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, _offerId.ToString());
        _names = [.. _recorded.Select(_ => _.Content).OfType<OperatorPublishedOffer>().Select(_ => _.Name.Value)];
    }

    [Fact] void should_record_only_what_is_not_addressed_to_another_product() => _names.ShouldContainOnly("Own", "Unaddressed");

    Task Publish(string name, ulong sequenceNumber, params string[] audiences) => _translator.Translate(
        new OfferPublished(name, ["analytics"], 5, [new(BillingInterval.Monthly, 4900, "EUR")]),
        InboxContext(_offerId.ToString(), sequenceNumber) with { NamedTags = [.. audiences.Select(audience => new NamedTag(WellKnownTags.Audience, audience))] },
        Operator,
        "ledger");
}
#endif
