// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Identity;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.Cue.given;
using Microsoft.Extensions.DependencyInjection;
using StartTour = Cratis.Showrunner.Cue.Starting.StartTour.StartTour;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress.given;

/// <summary>
/// Holds each request after it has read the history, until both have read it and neither has written yet.
/// </summary>
[Collection(ChronicleSpecs.Collection)]
public abstract class two_requests_reading_the_same_history : Specification
{
    protected static readonly TourId Tour = new("event-modeling");
    protected CommandScenario<object> _scenario;
    protected (object First, object Second) _requests;
    protected Task _firstRead;

    /// <summary>
    /// Gets the two requests to send to the command pipeline.
    /// </summary>
    protected abstract (object First, object Second) Requests { get; }

    async Task Establish()
    {
        _requests = Requests;
        var barrier = new ReadBarrier();
        _firstRead = barrier.FirstRead;
        // StartTour is first in the mixed race, so that its tour read arrives before FinishTour's.
        var heldTourReads = (_requests.First is StartTour ? 1 : 0) + (_requests.Second is StartTour ? 1 : 0);
        _scenario = new CommandScenario<object>().EnableDecisionReads();
        _scenario.Services.AddCue();
        _scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(People.SignedInAs(People.Me)));
        _scenario.Services.AddTransient<IViewerTours>(services => new HeldTours(services.GetRequiredService<IReadModels>(), barrier, heldTourReads));
        _scenario.Services.AddTransient<IViewerTourProgress>(services => new HeldProgress(services.GetRequiredService<IReadModels>(), barrier));

        // Initialize the lazily built pipeline before racing the command executions.
        (await _scenario.Validate(_requests.First)).ShouldBeSuccessful();
    }

    void Destroy() => _scenario.Dispose();

    sealed class ReadBarrier
    {
        readonly TaskCompletionSource _first = new(TaskCreationOptions.RunContinuationsAsynchronously);
        readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int _arrived;
        int _tourReads;

        public Task FirstRead => _first.Task;

        public bool ShouldHoldTourRead(int heldTourReads) => Interlocked.Increment(ref _tourReads) <= heldTourReads;

        public Task WaitForBothReads()
        {
            if (Interlocked.Increment(ref _arrived) == 2)
            {
                _both.SetResult();
            }
            else
            {
                _first.SetResult();
            }
            return _both.Task.WaitAsync(TimeSpan.FromSeconds(15));
        }
    }

    sealed class HeldTours(IReadModels readModels, ReadBarrier barrier, int heldTourReads) : IViewerTours
    {
        public async Task<StartedTours> Of(ViewerSubject viewer)
        {
            var history = await new ViewerTours(readModels).Of(viewer);
            // StartTour is done reading here. FinishTour and ReportTourPosition still have progress to read.
            if (barrier.ShouldHoldTourRead(heldTourReads))
            {
                await barrier.WaitForBothReads();
            }
            return history;
        }
    }

    sealed class HeldProgress(IReadModels readModels, ReadBarrier barrier) : IViewerTourProgress
    {
        public async Task<ViewerProgress> Of(ViewerSubject viewer)
        {
            var history = await new ViewerTourProgress(readModels).Of(viewer);
            await barrier.WaitForBothReads();
            return history;
        }
    }
}
#endif
