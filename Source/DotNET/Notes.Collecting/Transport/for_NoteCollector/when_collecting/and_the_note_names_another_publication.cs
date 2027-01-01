// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Notes.Collecting.given;
using Cratis.Showrunner.Notes.Collecting.Receiving;
using Cratis.Showrunner.Notes.Collecting.Transport.given;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Notes.Collecting.Transport.for_NoteCollector.when_collecting;

/// <summary>
/// The publication a note names is never trusted: the caller authenticated as one, so a note that names another is not
/// recorded, nor is the staged marker that follows it, and the notes of its own are.
/// </summary>
public class and_the_note_names_another_publication : a_note_collector
{
    readonly NoteId _foreign = NoteId.New();
    CollectOutcome _outcome;
    ulong? _position;

    async Task Because()
    {
        _outcome = await _collector.Collect(
            PublicationName,
            _publication,
            string.Empty,
            [
                Relayed(Given(Tenant.Value, OtherApplication), 4, _foreign),
                Relayed(new NoteGivenOnStagedApplication(Tenant.Value), 5, _foreign),
                Relayed(Given(Tenant.Value), 6)
            ]);
        (_, _position) = await _collector.Position(PublicationName, _publication, string.Empty);
    }

    [Fact] void should_store_the_rest_of_the_batch() => _outcome.ShouldEqual(CollectOutcome.Stored);
    [Fact] async Task should_not_record_anything_on_it() => (await Recorded(_foreign)).Count.ShouldEqual(0);
    [Fact] async Task should_record_the_note_of_the_publication() => (await Recorded()).Single().Content.ShouldBeOfExactType<NoteOnContextReceived>();
    [Fact] void should_move_past_it() => _position.ShouldEqual(6UL);
    [Fact] void should_log_it_as_a_warning() => _logger.Messages.Count(_ => _.Level == LogLevel.Warning).ShouldEqual(1);
    [Fact] void should_not_log_what_the_note_says() => _logger.Messages.Any(_ => _.Text.Contains("invoice", StringComparison.OrdinalIgnoreCase)).ShouldBeFalse();
    [Fact] void should_not_log_the_giver() => _logger.Messages.Any(_ => _.Text.Contains(ReceivedNotes.Giver.DisplayName.Value, StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
