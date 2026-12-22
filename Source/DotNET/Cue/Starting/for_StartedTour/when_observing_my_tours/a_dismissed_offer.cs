// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Starting.for_StartedTour.when_observing_my_tours;

/// <summary>
/// The person sees the tour whose offer they dismissed without starting it.
/// </summary>
public class a_dismissed_offer : a_my_tours_query
{
    void Establish() => Given(
        People.Me,
        new TourDismissed("event-modeling"));

    async Task Because() => await Ask();

    [Fact] void should_give_the_dismissed_tour() => Answer.Single().Id.ShouldEqual<TourId>("event-modeling");

    [Fact] void should_be_dismissed() => Answer.Single().Dismissed.ShouldBeTrue();

    [Fact] void should_not_be_started() => Answer.Single().Started.ShouldBeFalse();
}
#endif
