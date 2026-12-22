// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Starting.for_StartedTour.when_observing_my_tours;

/// <summary>
/// The person can continue the tour from their last position on another device.
/// </summary>
public class a_tour_stopped_in_on_another_machine : a_my_tours_query
{
    void Establish() => Given(
        People.Me,
        new TourStarted("event-modeling", People.Me),
        new TourPositionReached("event-modeling", "the-desk", 1),
        new TourPositionReached("event-modeling", "the-cards", 0));

    async Task Because() => await Ask();

    [Fact] void should_give_the_latest_position() => Answer.Single().Position.ShouldEqual(new TourPosition("the-cards", 0));

    [Fact] void should_be_started() => Answer.Single().Started.ShouldBeTrue();

    [Fact] void should_not_be_finished() => Answer.Single().Finished.ShouldBeFalse();
}
#endif
