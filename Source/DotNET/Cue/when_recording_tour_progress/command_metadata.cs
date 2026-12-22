// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Identity;
using Cratis.Chronicle.Identities;
using Cratis.Showrunner.Cue.given;
using Cratis.Showrunner.Cue.Progress.FinishTour;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// Immediately appended events carry the same context as returned events from the command.
/// </summary>
[Collection(ChronicleSpecs.Collection)]
public class command_metadata
{
    [Fact]
    async Task should_record_the_command_context_on_both_events()
    {
        using var scenario = new CommandScenario<FinishTour>();
        scenario.Services.AddCue();
        scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(People.SignedInAs(People.Me)));
        var provider = new BaseIdentityProvider();
        var identity = new Identity(People.Me.Value, "Tour viewer");
        provider.SetCurrentIdentity(identity);
        var tour = new TourId("event-modeling");

        var result = await scenario.Execute(new FinishTour(tour));

        result.ShouldBeSuccessful();
        var events = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
        events.Count.ShouldEqual(2);
        foreach (var @event in events)
        {
            var context = @event.Context;
            context.CorrelationId.ShouldEqual(result.CorrelationId);
            context.CausedBy.ShouldEqual(identity);
            context.EventSourceId.Value.ShouldEqual(ViewerId.For(People.Me).Value);
            context.Subject.ShouldEqual(ViewerId.SubjectOf(People.Me));
            var cause = context.Causation.Last(cause => cause.Type == CommandCausation.Type);
            cause.Properties[CommandCausation.CommandTypeFullNameProperty].ShouldEqual(typeof(FinishTour).FullName);
            cause.Properties[CommandCausation.EventSequenceIdProperty].ShouldEqual(scenario.EventLog.Id.Value);
            cause.Properties["tour"].ShouldEqual(tour.Value);
        }
    }
}
#endif
