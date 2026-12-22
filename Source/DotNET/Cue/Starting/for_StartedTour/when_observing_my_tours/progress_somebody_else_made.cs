// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Starting.for_StartedTour.when_observing_my_tours;

/// <summary>
/// A person cannot see another person’s position or finish.
/// </summary>
public class progress_somebody_else_made : a_my_tours_query
{
    void Establish() => Given(
        People.SomebodyElse,
        new TourPositionReached("event-modeling", "the-desk", 1),
        new TourFinished("event-modeling"));

    async Task Because() => await Ask();

    [Fact] void should_not_give_that_progress_to_the_person() => Answer.ShouldBeEmpty();
}
#endif
