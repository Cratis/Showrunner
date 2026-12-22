// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition.when_reporting_a_position;

/// <summary>
/// Moving one line within the same chapter updates the position without starting the tour again.
/// </summary>
public class a_tour_already_started : a_progressing_viewer<ReportTourPosition>
{
    void Establish() => Given(new TourStarted(EventModeling, People.Me), new TourPositionReached(EventModeling, Chapter, 0));

    async Task Because() => _result = await _scenario.Execute(new ReportTourPosition(EventModeling, Chapter, 1));

    [Fact]
    async Task should_record_it_for_the_person() =>
        await _scenario.ShouldHaveAppendedEvent<ReportTourPosition, TourPositionReached>(ViewerId.For(People.Me), e => e.Tour == EventModeling && e.Chapter == Chapter && e.Line == 1);

    [Fact] void should_append_only_the_position() => _scenario.AppendedEvents.Count.ShouldEqual(1);
}
#endif
