// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.Starting.StartTour.when_starting.given;

namespace Cratis.Showrunner.Cue.Starting.StartTour.when_starting;

/// <summary>
/// An earlier unkeyed start still counts.
/// </summary>
public class the_same_tour_twice : an_unkeyed_tour_history
{
    IReadOnlyList<AppendedEvent> _stored;

    protected override int EarlierStarts => 1;

    async Task Because()
    {
        _result = await _scenario.Execute(new StartTour(EventModeling));
        _stored = await _scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
    }

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact] void should_leave_the_unkeyed_history_unchanged() => _stored.Select(@event => @event.Content).ShouldEqual(_earlier);
}
#endif
