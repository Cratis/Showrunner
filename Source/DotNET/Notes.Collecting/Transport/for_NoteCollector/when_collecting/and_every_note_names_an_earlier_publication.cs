// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Notes.Collecting.Transport.given;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Notes.Collecting.Transport.for_NoteCollector.when_collecting;

/// <summary>
/// An application that is published again gets a new publication id, and its outbox may still hold a whole batch of notes
/// that name the earlier one. The position moves past them, so the batch is not sent again.
/// </summary>
public class and_every_note_names_an_earlier_publication : a_note_collector
{
    CollectOutcome _outcome;
    ulong? _position;
    string[] _warnings;

    async Task Because()
    {
        _outcome = await _collector.Collect(
            PublicationName,
            _publication,
            string.Empty,
            [
                Relayed(Given(Tenant.Value, OtherApplication), 1, NoteId.New()),
                Relayed(Given(Tenant.Value, OtherApplication), 2, NoteId.New())
            ]);
        (_, _position) = await _collector.Position(PublicationName, _publication, string.Empty);
        _warnings = _logger.Messages.Where(_ => _.Level == LogLevel.Warning).Select(_ => _.Text).ToArray();
    }

    [Fact] void should_answer_as_if_they_were_stored() => _outcome.ShouldEqual(CollectOutcome.Stored);
    [Fact] async Task should_record_only_the_position() => (await RecordedAnywhere()).Single().Content.ShouldBeOfExactType<NoteSequenceCollected>();
    [Fact] void should_move_past_them() => _position.ShouldEqual(2UL);
    [Fact] void should_log_one_warning() => _warnings.Length.ShouldEqual(1);
    [Fact] void should_log_the_publication_that_relayed_them() => _warnings.Single().ShouldContain(PublicationName.Value);
    [Fact] void should_log_how_many_were_skipped() => _warnings.Single().ShouldContain("2 event(s)");
}
#endif
