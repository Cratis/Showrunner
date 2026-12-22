// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.FinishTour.when_finishing;

/// <summary>
/// Finishing a tour without recorded progress starts it first.
/// </summary>
public class a_tour_never_started : a_progressing_viewer<FinishTour>
{
    async Task Because() => _result = await _scenario.Execute(new FinishTour(EventModeling));

    [Fact]
    async Task should_record_the_start_then_the_finish() =>
        await _scenario.ShouldHaveAppendedEventsInOrder(new TourStarted(EventModeling, People.Me), new TourFinished(EventModeling));

    [Fact]
    void should_record_both_events_for_the_person() =>
        _scenario.AppendedEvents.All(e => e.Event.Context.EventSourceId.Value == ViewerId.For(People.Me).Value).ShouldBeTrue();
}
#endif
