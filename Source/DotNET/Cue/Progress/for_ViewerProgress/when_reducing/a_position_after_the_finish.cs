// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.for_ViewerProgress.when_reducing;

/// <summary>
/// Rewatching a tour updates the position without undoing the finish.
/// </summary>
public class a_position_after_the_finish : a_read_model<ViewerProgress>
{
    TourProgress _tour;

    async Task Because()
    {
        await Happened(new TourStarted("event-modeling", People.Me), new TourFinished("event-modeling"), new TourPositionReached("event-modeling", "the-cards", 0));
        _tour = _scenario.Instance.For("event-modeling")!;
    }

    [Fact] void should_stay_finished() => _tour.Finished.ShouldBeTrue();

    [Fact] void should_keep_the_new_position() => _tour.Position.ShouldEqual(new TourPosition("the-cards", 0));
}
#endif
