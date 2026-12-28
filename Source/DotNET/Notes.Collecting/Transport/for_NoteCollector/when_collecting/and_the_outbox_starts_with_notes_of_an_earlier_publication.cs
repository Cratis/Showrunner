// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Notes.Collecting.Receiving;
using Cratis.Showrunner.Notes.Collecting.Transport.given;

namespace Cratis.Showrunner.Notes.Collecting.Transport.for_NoteCollector.when_collecting;

/// <summary>
/// An application that is published again gets a new publication id, and its outbox may still hold notes that name the
/// earlier one. They must not hold up the notes that come after them.
/// </summary>
public class and_the_outbox_starts_with_notes_of_an_earlier_publication : a_note_collector
{
    readonly NoteId _old = NoteId.New();
    ulong? _position;

    async Task Establish() =>
        await _collector.Collect(PublicationName, _publication, string.Empty, [Relayed(Given(Tenant.Value, OtherApplication), 1, _old)]);

    async Task Because()
    {
        await _collector.Collect(PublicationName, _publication, string.Empty, [Relayed(Given(Tenant.Value), 2)]);
        (_, _position) = await _collector.Position(PublicationName, _publication, string.Empty);
    }

    [Fact] async Task should_not_record_the_old_note() => (await Recorded(_old)).Count.ShouldEqual(0);
    [Fact] async Task should_record_the_new_note() => (await Recorded()).Single().Content.ShouldBeOfExactType<NoteOnContextReceived>();
    [Fact] void should_move_past_the_new_note() => _position.ShouldEqual(2UL);
}
#endif
