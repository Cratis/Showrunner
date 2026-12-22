// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Identity;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.Cue.given;
using Cratis.Showrunner.Cue.Starting.StartTour;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// A command fails rather than recording or silently skipping a milestone if its key identifies a different fact.
/// </summary>
[Collection(ChronicleSpecs.Collection)]
public class a_key_that_already_identifies_a_different_event
{
    [Fact]
    async Task should_fail_without_writing_another_event()
    {
        using var scenario = new CommandScenario<StartTour>();
        scenario.Services.AddCue();
        scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(People.SignedInAs(People.Me)));
        var viewerId = ViewerId.For(People.Me);
        var existing = new TourStarted("another-tour", People.Me);
        var seeded = await scenario.EventLog.AppendMany([new EventForEventSourceId(viewerId, existing)
        {
            Subject = ViewerId.SubjectOf(People.Me),
            // The released key for person-1 / chapter-é / TourStarted, independently calculated. An altered
            // format would let the command succeed instead of hitting the stored key and failing.
            IdempotencyKey = new("c859eb22633255c2bb1dd5ad75e65b920c2ce711fc8740f423f062772868af61")
        }]);
        seeded.IsSuccess.ShouldBeTrue();
        var command = new StartTour("chapter-é");
        (await scenario.Validate(command)).ShouldBeSuccessful();

        var result = await scenario.Execute(command);

        result.HasExceptions.ShouldBeTrue();
        var stored = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
        stored.Single().Content.ShouldEqual(existing);
    }
}
#endif
