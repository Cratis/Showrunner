// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// The guided-tour progress of one person.
/// </summary>
/// <param name="Id">The person's event source id.</param>
/// <param name="Tours">The person's tours, in the order they first appear in the history.</param>
public record ViewerProgress(ViewerId Id, IEnumerable<TourProgress> Tours)
{
    /// <summary>
    /// Gets the person's progress in a tour.
    /// </summary>
    /// <param name="tour">The tour.</param>
    /// <returns>The progress, or nothing if the person has no history for the tour.</returns>
    public TourProgress? For(TourId tour) => Tours.FirstOrDefault(progress => progress.Tour == tour);

    /// <summary>
    /// Marks a tour as started.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ViewerProgress Reduce(TourStarted @event, ViewerProgress? current, EventContext context) =>
        Upsert(@event.Tour, current, context, progress => progress with { Started = true });

    /// <summary>
    /// Records the latest position without changing whether the tour was finished.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ViewerProgress Reduce(TourPositionReached @event, ViewerProgress? current, EventContext context) =>
        Upsert(@event.Tour, current, context, progress => progress with { Started = true, Position = new(@event.Chapter, @event.Line) });

    /// <summary>
    /// Marks a tour as finished.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ViewerProgress Reduce(TourFinished @event, ViewerProgress? current, EventContext context) =>
        Upsert(@event.Tour, current, context, progress => progress with { Started = true, Finished = true });

    /// <summary>
    /// Marks the offer to start a tour as dismissed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ViewerProgress Reduce(TourDismissed @event, ViewerProgress? current, EventContext context) =>
        Upsert(@event.Tour, current, context, progress => progress with { Dismissed = true });

    static ViewerProgress Upsert(TourId tour, ViewerProgress? current, EventContext context, Func<TourProgress, TourProgress> update)
    {
        var state = current ?? new ViewerProgress(new ViewerId(context.EventSourceId.Value), []);
        var existing = state.For(tour);
        var updated = update(existing ?? new TourProgress(tour, false, false, false, null));
        if (existing == updated)
        {
            return state;
        }

        return state with
        {
            Tours = existing is null
                ? [.. state.Tours, updated]
                : [.. state.Tours.Select(progress => progress.Tour == tour ? updated : progress)]
        };
    }
}
