// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Monads;

namespace Cratis.Showrunner.Cue.Progress.DismissTour;

/// <summary>
/// Records that the signed-in person dismissed the offer to start a guided tour.
/// </summary>
/// <param name="Tour">The tour.</param>
[Command]
[Authorize]
public record DismissTour(TourId Tour)
{
    /// <summary>
    /// Finds out who is making the request and what they have already recorded about the tour.
    /// </summary>
    /// <param name="viewer">The signed-in person.</param>
    /// <param name="progress">Each person's tour progress.</param>
    /// <returns>The person's current state, or why they cannot make the request.</returns>
    public async Task<Result<TourDismissal, ValidationResult>> Provide(ISignedInViewer viewer, IViewerTourProgress progress)
    {
        if (!viewer.IsSignedIn)
        {
            return ValidationResult.Error("Sign in to dismiss a tour.");
        }

        var subject = viewer.Subject;
        var current = await progress.Of(subject);
        return new TourDismissal(subject, current.For(Tour)?.Dismissed == true);
    }

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="decision">The person and what they already recorded.</param>
    /// <param name="eventLog">The log where the tour events are recorded.</param>
    /// <param name="context">The executing command context.</param>
    /// <returns>A task that completes when the event log has settled the append, if there is anything to record.</returns>
#pragma warning disable ARCCHR0007 // Arc cannot enroll keyed events. An immediate keyed append makes a concurrent repeat a successful no-op.
    public async Task Handle(TourDismissal decision, IEventLog eventLog, CommandContext context)
#pragma warning restore ARCCHR0007
    {
        if (!decision.AlreadyDismissed)
        {
            await TourEventAppender.Append(eventLog, context, decision.Viewer, Tour, new TourDismissed(Tour));
        }
    }
}
