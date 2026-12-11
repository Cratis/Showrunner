// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.GuestList.Authoring.given;

namespace Cratis.Showrunner.GuestList.Authoring.SuspendPart.when_suspending_a_part;

/// <summary>
/// A part suspended in one rehearsal is its own decision: it can still be suspended in another, and one already suspended in
/// a rehearsal under another spelling of its name records nothing.
/// </summary>
public class for_a_rehearsal : a_guest_list_command<SuspendPart>
{
    CommandResult _again;
    CommandResult _another;
    CommandResult _misnamed;

    void Establish() => Given(Guests.RehearsalSuspension);

    async Task Because()
    {
        _again = await _scenario.Execute(new SuspendPart(Guests.Product, SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.FleetReports, "staging"));
        _another = await _scenario.Execute(new SuspendPart(Guests.Product, SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.FleetReports, "partner-test"));
        _misnamed = await _scenario.Execute(new SuspendPart(Guests.Product, SuspensionLevel.Rehearsal, Guests.Acme, UserId.NotSet, Guests.FleetReports, Guests.Staging));
    }

    [Fact] void should_succeed_for_the_same_rehearsal() => _again.ShouldBeSuccessful();
    [Fact] void should_succeed_for_another_rehearsal() => _another.ShouldBeSuccessful();
    [Fact] void should_refuse_a_rehearsal_suspension_naming_a_tenant() => _misnamed.ShouldNotBeSuccessful();
    [Fact] void should_append_only_the_suspension_for_the_other_rehearsal() => _scenario.AppendedEvents.Count.ShouldEqual(1);

    [Fact]
    async Task should_append_the_suspension_for_the_other_rehearsal() =>
        await _scenario.ShouldHaveAppendedEvent<SuspendPart, PartSuspensionDecided>(
            new EventSourceId(Guests.Product.Value),
            e => e.Level == SuspensionLevel.Rehearsal && e.Rehearsal == "partner-test" && e.Part == Guests.FleetReports && e.TenantId == TenantId.NotSet);
}
#endif
