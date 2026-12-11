// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.GuestList.given;
using Cratis.Showrunner.GuestList.Receiving.for_AudienceReceipts.given;
using AudienceDecision = Cratis.Showrunner.GuestList.Contracts.Availability.AudienceDecision;

namespace Cratis.Showrunner.GuestList.Receiving.for_AudienceReceipts.when_receiving;

/// <summary>
/// The receipt of a decision for a rehearsal names the rehearsal, as the product recorded it, and no tenant, user or system.
/// </summary>
public class a_decision_recorded_for_a_rehearsal : receipts_for_a_product
{
    async Task Because()
    {
        await _receipts.Receive(AudienceDecision.Granted, AudienceLevel.Rehearsal, Guests.Plus, Recorded(EventStoreNamespaceName.Default, GuestListStreams.Rehearsal(Guests.Staging), Guests.At(5)));
        await ReadPublished();
    }

    [Fact] void should_say_the_rehearsal_level() => Receipt(0).Level.ShouldEqual(AudienceLevel.Rehearsal);
    [Fact] void should_name_the_rehearsal() => Receipt(0).Rehearsal.ShouldEqual(new RehearsalName("staging"));
    [Fact] void should_name_no_tenant() => Receipt(0).TenantId.ShouldEqual(TenantId.NotSet);
    [Fact] void should_name_no_user() => Receipt(0).UserId.ShouldEqual(UserId.NotSet);
    [Fact] void should_name_no_system() => Receipt(0).ClientId.ShouldEqual(SystemClientId.NotSet);
}
#endif
