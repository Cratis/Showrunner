// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Notes.Collecting.Receiving;
using Cratis.Showrunner.Notes.Collecting.Transport.given;

namespace Cratis.Showrunner.Notes.Collecting.Transport.for_NoteCollector.when_collecting;

/// <summary>
/// A withdrawal, a staged marker and a second note under the same id say nothing about where the note came from, so
/// each is held against the note that was recorded: another publication cannot change it.
/// </summary>
public class and_the_note_was_recorded_from_another_publication : a_note_collector
{
    CollectOutcome _outcome;

    async Task Establish() =>
        await _collector.Collect(OtherPublicationName, _otherPublication, string.Empty, [Relayed(Given(Tenant.Value, OtherApplication), 4)]);

    async Task Because() =>
        _outcome = await _collector.Collect(
            PublicationName,
            _publication,
            string.Empty,
            [
                Relayed(new NoteGivenOnStagedApplication(Tenant.Value), 4),
                Relayed(Given(Tenant.Value), 5),
                Relayed(new NoteWithdrawn(Tenant.Value), 6),
                Relayed(Given(Tenant.Value), 7) with { EventSourceId = _noteId.Value.ToString("B").ToUpperInvariant() }
            ]);

    [Fact] void should_store_the_batch() => _outcome.ShouldEqual(CollectOutcome.Stored);
    [Fact] async Task should_not_mark_the_note_as_staged() => (await Recorded()).Any(_ => _.Content is NoteOnStagedApplicationReceived).ShouldBeFalse();
    [Fact] async Task should_not_withdraw_the_note() => (await Recorded()).Any(_ => _.Content is NoteWithdrawalReceived).ShouldBeFalse();
    [Fact] async Task should_not_record_a_second_note_under_its_id() => (await Recorded()).Count(_ => _.Content is NoteOnContextReceived).ShouldEqual(1);
    [Fact] async Task should_not_record_a_second_note_under_another_spelling_of_its_id() => (await RecordedAnywhere()).Count(_ => _.Content is NoteOnContextReceived).ShouldEqual(1);
}
#endif
