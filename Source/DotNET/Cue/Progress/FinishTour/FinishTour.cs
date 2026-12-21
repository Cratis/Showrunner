// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Monads;

namespace Cratis.Showrunner.Cue.Progress.FinishTour;

/// <summary>
/// Records that the signed-in person finished a guided tour.
/// </summary>
/// <param name="Tour">The tour.</param>
[Command]
[Authorize]
public record FinishTour(TourId Tour)
{
    /// <summary>
    /// Finds out who is making the request and what they have already recorded about the tour.
    /// </summary>
    /// <param name="viewer">The signed-in person.</param>
    /// <param name="tours">What each person has started.</param>
    /// <param name="progress">Each person's tour progress.</param>
    /// <returns>The person's current state, or why they cannot make the request.</returns>
    public async Task<Result<TourFinish, ValidationResult>> Provide(ISignedInViewer viewer, IViewerTours tours, IViewerTourProgress progress)
    {
        if (!viewer.IsSignedIn)
        {
            return ValidationResult.Error("Sign in to finish a tour.");
        }

        var subject = viewer.Subject;
        var started = await tours.Of(subject);
        var current = await progress.Of(subject);
        return new TourFinish(subject, started.Has(Tour), current.For(Tour)?.Finished == true);
    }

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="decision">The person and what they already recorded.</param>
    /// <returns>The finish event, preceded by a start if needed, or nothing when already finished.</returns>
    public IEnumerable<EventForEventSourceId> Handle(TourFinish decision)
    {
        if (decision.AlreadyFinished)
        {
            yield break;
        }

        var id = ViewerId.For(decision.Viewer);
        var subject = ViewerId.SubjectOf(decision.Viewer);

        if (!decision.Started)
        {
            yield return new EventForEventSourceId(id, new TourStarted(Tour, decision.Viewer)) { Subject = subject };
        }

        yield return new EventForEventSourceId(id, new TourFinished(Tour)) { Subject = subject };
    }
}
