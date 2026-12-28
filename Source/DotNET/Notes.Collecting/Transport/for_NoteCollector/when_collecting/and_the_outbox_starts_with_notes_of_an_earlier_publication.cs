// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Notes.Collecting.Receiving;
using Cratis.Showrunner.Notes.Collecting.Transport.given;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Notes.Collecting.Transport.for_NoteCollector.when_collecting;

/// <summary>
/// An application that is published again gets a new publication id, and its outbox may still hold notes that name the
/// earlier one. They must not hold up the notes that come after them.
/// </summary>
public class and_the_outbox_starts_with_notes_of_an_earlier_publication : a_note_collector
{
    readonly NoteId _firstOld = NoteId.New();
    readonly NoteId _secondOld = NoteId.New();
    CollectOutcome _outcomeOfOldNotes;
    ulong? _positionAfterOldNotes;
    ulong? _positionAfterNewNote;
    string[] _warnings;

    async Task Because()
    {
        _outcomeOfOldNotes = await _collector.Collect(
            PublicationName,
            _publication,
            string.Empty,
            [
                Relayed(Given(Tenant.Value, OtherApplication), 1, _firstOld),
                Relayed(Given(Tenant.Value, OtherApplication), 2, _secondOld)
            ]);
        (_, _positionAfterOldNotes) = await _collector.Position(PublicationName, _publication, string.Empty);
        await _collector.Collect(PublicationName, _publication, string.Empty, [Relayed(Given(Tenant.Value), 3)]);
        (_, _positionAfterNewNote) = await _collector.Position(PublicationName, _publication, string.Empty);
        _warnings = _logger.Messages.Where(_ => _.Level == LogLevel.Warning).Select(_ => _.Text).ToArray();
    }

    [Fact] void should_answer_as_if_the_old_notes_were_stored() => _outcomeOfOldNotes.ShouldEqual(CollectOutcome.Stored);
    [Fact] void should_move_past_the_old_notes() => _positionAfterOldNotes.ShouldEqual(2UL);
    [Fact] async Task should_not_record_the_first_old_note() => (await Recorded(_firstOld)).Count.ShouldEqual(0);
    [Fact] async Task should_not_record_the_second_old_note() => (await Recorded(_secondOld)).Count.ShouldEqual(0);
    [Fact] async Task should_record_the_new_note() => (await Recorded()).Single().Content.ShouldBeOfExactType<NoteOnContextReceived>();
    [Fact] void should_move_past_the_new_note() => _positionAfterNewNote.ShouldEqual(3UL);
    [Fact] void should_log_one_warning_for_the_batch() => _warnings.Length.ShouldEqual(1);
    [Fact] void should_log_the_publication_that_relayed_them() => _warnings.Single().ShouldContain(PublicationName.Value);
    [Fact] void should_log_how_many_were_skipped() => _warnings.Single().ShouldContain("2 event(s)");
}
#endif
