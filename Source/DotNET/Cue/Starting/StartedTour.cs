// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ReactiveSubject = System.Reactive.Subjects.Subject;

namespace Cratis.Showrunner.Cue.Starting;

/// <summary>
/// A guided tour the signed-in person has started, finished or dismissed.
/// </summary>
/// <param name="Id">The tour.</param>
[ReadModel]
public record StartedTour(TourId Id)
{
    /// <summary>
    /// Gets whether the person started the tour.
    /// </summary>
    public bool Started { get; init; }

    /// <summary>
    /// Gets whether the person finished the tour.
    /// </summary>
    public bool Finished { get; init; }

    /// <summary>
    /// Gets whether the person dismissed the offer to start the tour.
    /// </summary>
    public bool Dismissed { get; init; }

    /// <summary>
    /// Gets where the person stopped, if recorded.
    /// </summary>
    public TourPosition? Position { get; init; }

    /// <summary>
    /// Observes the tours the signed-in person has started, finished or dismissed, and where they stopped.
    /// </summary>
    /// <remarks>
    /// Nothing is returned for someone who is not signed in. The answer follows the event log: a change recorded a moment
    /// ago may not be in it yet. Updates from another device reach this one without a reload.
    /// </remarks>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <param name="viewer">The signed-in person.</param>
    /// <returns>The person's tours and progress, updated as changes are recorded.</returns>
    [Authorize]
    public static ISubject<IEnumerable<StartedTour>> ByMe(IReadModels readModels, ISignedInViewer viewer)
    {
        if (!viewer.IsSignedIn)
        {
            return new BehaviorSubject<IEnumerable<StartedTour>>([]);
        }

        var id = ViewerId.For(viewer.Subject);
        var observed = readModels.Observe<ViewerProgress>(progress => progress.Id == id)
            .Select(histories => (IEnumerable<StartedTour>)[.. histories.SelectMany(history => history.Tours).Select(tour => new StartedTour(tour.Tour)
            {
                Started = tour.Started,
                Finished = tour.Finished,
                Dismissed = tour.Dismissed,
                Position = tour.Position
            })]);
        return ReactiveSubject.Create<IEnumerable<StartedTour>>(Observer.Create<IEnumerable<StartedTour>>(_ => { }), observed);
    }
}
