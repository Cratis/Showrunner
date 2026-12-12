// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.GuestList.Authoring.given;

namespace Cratis.Showrunner.GuestList.Authoring.ResumePart.when_resuming_a_part;

/// <summary>
/// A resume for a rehearsal ends the suspension of that rehearsal only: it leaves the system's suspension of the same part in
/// place, and a resume for another rehearsal records nothing.
/// </summary>
public class for_a_rehearsal : a_guest_list_command<ResumePart>
{
    CommandResult _another;

    void Establish() => Given(Guests.SystemSuspension, Guests.RehearsalSuspension);

    async Task Because()
    {
        _another = await _scenario.Execute(new ResumePart(Guests.Product, SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.FleetReports, "partner-test"));
        _result = await _scenario.Execute(new ResumePart(Guests.Product, SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.FleetReports, Guests.Staging));
    }

    [Fact] void should_succeed_for_another_rehearsal() => _another.ShouldBeSuccessful();
    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_append_only_the_resume_of_the_rehearsal_that_was_suspended() => _scenario.AppendedEvents.Count.ShouldEqual(1);

    [Fact]
    async Task should_append_that_it_was_resumed_for_that_rehearsal() =>
        await _scenario.ShouldHaveAppendedEvent<ResumePart, PartResumeDecided>(
            new EventSourceId(Guests.Product.Value),
            e => e.Level == SuspensionLevel.Rehearsal && e.Rehearsal == Guests.Staging && e.Part == Guests.FleetReports);
}
#endif
