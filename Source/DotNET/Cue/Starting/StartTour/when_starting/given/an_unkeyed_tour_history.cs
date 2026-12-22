// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Starting.StartTour.when_starting.given;

/// <summary>
/// Records the earlier starts the way versions without keyed appends did.
/// </summary>
public abstract class an_unkeyed_tour_history : a_starting_viewer
{
    protected IEnumerable<TourStarted> _earlier;

    /// <summary>
    /// Gets how many starts the earlier version recorded for the same tour.
    /// </summary>
    protected abstract int EarlierStarts { get; }

    async Task Establish()
    {
        _scenario.EnableDecisionReads();
        _earlier = Enumerable.Repeat(new TourStarted(EventModeling, People.Me), EarlierStarts);
        var seeded = await _scenario.EventLog.AppendMany(ViewerId.For(People.Me), _earlier);
        seeded.IsSuccess.ShouldBeTrue();
    }
}
#endif
