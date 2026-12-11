// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.given;
using Cratis.Showrunner.GuestList.Receiving.for_GuestListInbox.given;

namespace Cratis.Showrunner.GuestList.Receiving.for_GuestListInbox.when_receiving;

/// <summary>
/// A grant and a suspension for a rehearsal are recorded in the product's own namespace, in the rehearsal's own stream, under
/// one spelling of its name. A rehearsal decision that names no rehearsal, or one that cannot be a rehearsal, is not recorded,
/// so it never lands in production.
/// </summary>
public class decisions_for_a_rehearsal : a_guest_list_inbox
{
    static readonly PartPath _part = "Fleet/Reports";

    async Task Because()
    {
        await Delivered(Guests.GrantToRehearsal(Guests.Plus));
        await Delivered(new PartSuspended(Guests.Product, SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, _part, "STAGING"));
        await Delivered(Guests.GrantToRehearsal(Guests.Preview, RehearsalName.NotSet));
        await Delivered(Guests.GrantToRehearsal(Guests.Preview, "Production"));
        await Delivered(Guests.GrantToRehearsal(Guests.Preview) with { Rehearsal = null });
        await ReadRecorded();
    }

    [Fact] void should_record_the_grant_and_the_suspension_only() => _recordedForTheProduct.Count.ShouldEqual(2);
    [Fact] void should_record_the_grant() => _recordedForTheProduct[0].Content.ShouldEqual(new AudienceGrantRecorded(AudienceLevel.Rehearsal, Guests.Plus));
    [Fact] void should_record_the_suspension() => _recordedForTheProduct[1].Content.ShouldEqual(new PartSuspensionRecorded(SuspensionLevel.Rehearsal, _part));
    [Fact] void should_record_both_in_the_stream_of_the_rehearsal() => _recordedForTheProduct.Select(_ => _.Context.EventSourceId.Value).ShouldEqual(["rehearsal:staging", "rehearsal:staging"]);
    [Fact] void should_record_nothing_for_the_tenant() => _recordedForAcme.ShouldBeEmpty();
}
#endif
