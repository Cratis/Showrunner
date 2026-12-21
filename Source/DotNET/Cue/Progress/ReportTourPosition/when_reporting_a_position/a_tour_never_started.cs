// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition.when_reporting_a_position;

/// <summary>
/// The first position also starts the tour.
/// </summary>
public class a_tour_never_started : a_progressing_viewer<ReportTourPosition>
{
    async Task Because() => _result = await _scenario.Execute(new ReportTourPosition(EventModeling, Chapter, 1));

    [Fact]
    async Task should_record_the_start_then_the_position() =>
        await _scenario.ShouldHaveAppendedEventsInOrder(new TourStarted(EventModeling, People.Me), new TourPositionReached(EventModeling, Chapter, 1));

    [Fact] void should_append_only_those_two_events() => _scenario.AppendedEvents.Count.ShouldEqual(2);

    [Fact]
    void should_record_both_events_for_the_person() =>
        _scenario.AppendedEvents.All(e => e.Event.Context.EventSourceId.Value == ViewerId.For(People.Me).Value && e.Event.Context.Subject == ViewerId.SubjectOf(People.Me)).ShouldBeTrue();
}
#endif
