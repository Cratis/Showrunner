// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.FinishTour.when_finishing;

/// <summary>
/// Finishing a started tour records only the finish.
/// </summary>
public class a_started_tour : a_progressing_viewer<FinishTour>
{
    void Establish() => Given(new TourStarted(EventModeling, People.Me));

    async Task Because() => _result = await _scenario.Execute(new FinishTour(EventModeling));

    [Fact]
    async Task should_record_it_for_the_person() =>
        await _scenario.ShouldHaveAppendedEvent<FinishTour, TourFinished>(ViewerId.For(People.Me), e => e.Tour == EventModeling);

    [Fact] void should_append_only_the_finish() => _scenario.AppendedEvents.Count.ShouldEqual(1);
}
#endif
