// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition.when_reporting_a_position;

/// <summary>
/// A person can continue to record their position when watching a finished tour again.
/// </summary>
public class a_tour_already_finished : a_progressing_viewer<ReportTourPosition>
{
    void Establish() => Given(new TourStarted(EventModeling, People.Me), new TourFinished(EventModeling));

    async Task Because() => _result = await _scenario.Execute(new ReportTourPosition(EventModeling, Chapter, 1));

    [Fact]
    async Task should_record_it_for_the_person() =>
        await _scenario.ShouldHaveAppendedEvent<ReportTourPosition, TourPositionReached>(ViewerId.For(People.Me), e => e.Tour == EventModeling && e.Chapter == Chapter && e.Line == 1);
}
#endif
