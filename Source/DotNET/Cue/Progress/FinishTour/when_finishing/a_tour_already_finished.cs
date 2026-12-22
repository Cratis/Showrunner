// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.FinishTour.when_finishing;

/// <summary>
/// Finishing a tour twice records only the first finish.
/// </summary>
public class a_tour_already_finished : a_progressing_viewer<FinishTour>
{
    void Establish() => Given(new TourStarted(EventModeling, People.Me), new TourFinished(EventModeling));

    async Task Because() => _result = await _scenario.Execute(new FinishTour(EventModeling));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact] async Task should_not_append_anything() => await _scenario.ShouldNotHaveAppendedEvents();
}
#endif
