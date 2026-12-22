// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Identity;
using Cratis.Showrunner.Cue.given;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.Cue.Starting.StartTour.when_starting;

/// <summary>
/// Starting a tour twice appends nothing the second time.
/// </summary>
[Collection(ChronicleSpecs.Collection)]
public class the_same_tour_twice
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    async Task should_leave_earlier_unkeyed_starts_unchanged(int earlierStarts)
    {
        using var scenario = new CommandScenario<StartTour>().EnableDecisionReads();
        scenario.Services.AddCue();
        scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(People.SignedInAs(People.Me)));
        var tour = new TourId("event-modeling");
        var earlier = new TourStarted(tour, People.Me);
        var seeded = await scenario.EventLog.AppendMany(ViewerId.For(People.Me), Enumerable.Repeat(earlier, earlierStarts));
        seeded.IsSuccess.ShouldBeTrue();

        var result = await scenario.Execute(new StartTour(tour));

        result.ShouldBeSuccessful();
        var stored = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
        stored.Select(@event => @event.Content).ShouldEqual(Enumerable.Repeat(earlier, earlierStarts));
    }
}
#endif
