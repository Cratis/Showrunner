// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition.when_reporting_a_position;

/// <summary>
/// Reporting the same position again succeeds without adding another fact.
/// </summary>
public class the_position_already_recorded : a_progressing_viewer<ReportTourPosition>
{
    void Establish() => Given(new TourStarted(EventModeling, People.Me), new TourPositionReached(EventModeling, Chapter, 1));

    async Task Because() => _result = await _scenario.Execute(new ReportTourPosition(EventModeling, Chapter, 1));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact] async Task should_not_append_anything() => await _scenario.ShouldNotHaveAppendedEvents();
}
#endif
