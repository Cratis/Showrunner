// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.Cue.given;
using Cratis.Showrunner.Cue.Starting.StartTour;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// A command fails rather than recording or silently skipping a milestone if its key identifies a different fact.
/// </summary>
public class a_key_that_already_identifies_a_different_event : a_starting_viewer
{
    readonly TourStarted _existing = new("another-tour", People.Me);
    readonly StartTour _command = new("chapter-é");
    IReadOnlyList<AppendedEvent> _stored;

    protected override IEnumerable<string> Tours => [];

    async Task Establish()
    {
        var seeded = await _scenario.EventLog.AppendMany([new EventForEventSourceId(ViewerId.For(People.Me), _existing)
        {
            Subject = ViewerId.SubjectOf(People.Me),
            // The released key for person-1 / chapter-é / TourStarted, independently calculated. An altered
            // format would let the command succeed instead of hitting the stored key and failing.
            IdempotencyKey = new("c859eb22633255c2bb1dd5ad75e65b920c2ce711fc8740f423f062772868af61")
        }]);
        seeded.IsSuccess.ShouldBeTrue();
        (await _scenario.Validate(_command)).ShouldBeSuccessful();
    }

    async Task Because()
    {
        _result = await _scenario.Execute(_command);
        _stored = await _scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
    }

    [Fact]
    void should_fail_with_a_content_conflict() =>
        _result.ExceptionMessages.ShouldContain(message => message.Contains($"{nameof(IdempotencyKeyConflict)}={IdempotencyConflictReason.Content}", StringComparison.Ordinal));

    [Fact] void should_leave_only_the_existing_event() => _stored.Single().Content.ShouldEqual(_existing);
}
#endif
