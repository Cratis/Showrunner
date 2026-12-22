// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition.when_reporting_a_position;

/// <summary>
/// A position cannot be recorded for an unknown tour.
/// </summary>
public class a_tour_the_application_does_not_have : a_progressing_viewer<ReportTourPosition>
{
    async Task Because() => _result = await _scenario.Execute(new ReportTourPosition("a-tour-nobody-made", Chapter, 1));

    [Fact] void should_not_be_valid() => _result.ShouldBeRejected();

    [Fact] async Task should_not_append_anything() => await _scenario.ShouldNotHaveAppendedEvents();
}
#endif
