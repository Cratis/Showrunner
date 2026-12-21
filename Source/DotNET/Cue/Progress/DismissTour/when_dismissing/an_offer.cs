// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.DismissTour.when_dismissing;

/// <summary>
/// Dismissal records that the person closed the offer without starting the tour.
/// </summary>
public class an_offer : a_progressing_viewer<DismissTour>
{
    async Task Because() => _result = await _scenario.Execute(new DismissTour(EventModeling));

    [Fact]
    async Task should_record_it_for_the_person() =>
        await _scenario.ShouldHaveAppendedEvent<DismissTour, TourDismissed>(ViewerId.For(People.Me), e => e.Tour == EventModeling);

    [Fact] void should_append_only_the_dismissal() => _scenario.AppendedEvents.Count.ShouldEqual(1);
}
#endif
