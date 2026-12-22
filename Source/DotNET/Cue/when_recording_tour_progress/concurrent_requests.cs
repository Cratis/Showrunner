// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Identity;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.Cue.Progress.DismissTour;
using Cratis.Showrunner.Cue.Progress.FinishTour;
using Cratis.Showrunner.Cue.Progress.ReportTourPosition;
using Cratis.Showrunner.Cue.Starting.StartTour;
using Cratis.Showrunner.Cue.given;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// Overlapping commands decide from the same history, but cannot record a tour milestone twice.
/// </summary>
[Collection(ChronicleSpecs.Collection)]
public class concurrent_requests
{
    static readonly TourId _tour = new("event-modeling");
    static readonly ChapterId _chapter = new("the-desk");

    [Theory]
    [InlineData(typeof(StartTour), typeof(TourStarted))]
    [InlineData(typeof(FinishTour), typeof(TourStarted), typeof(TourFinished))]
    [InlineData(typeof(DismissTour), typeof(TourDismissed))]
    async Task should_record_each_milestone_once(Type commandType, params Type[] expected)
    {
        var command = Activator.CreateInstance(commandType, _tour)!;
        var holdTours = command is StartTour;
        using var scenario = Arrange(new ReadBarrier(), holdTours ? ReadToHold.Tours : ReadToHold.Progress);

        await ExecuteTogether(scenario, command, command);

        await ShouldHaveRecorded(scenario, expected);
    }

    [Fact]
    async Task should_record_one_start_when_starting_and_finishing()
    {
        var barrier = new ReadBarrier();
        using var scenario = Arrange(barrier, ReadToHold.FirstToursAndProgress);

        await ExecuteTogether(scenario, new StartTour(_tour), new FinishTour(_tour), barrier.FirstRead);

        await ShouldHaveRecorded(scenario, typeof(TourStarted), typeof(TourFinished));
    }

    [Fact]
    async Task should_record_one_start_and_both_positions_when_reporting_two_positions()
    {
        using var scenario = Arrange(new ReadBarrier(), ReadToHold.Progress);

        await ExecuteTogether(scenario, new ReportTourPosition(_tour, _chapter, 1), new ReportTourPosition(_tour, _chapter, 2));

        await ShouldHaveRecorded(scenario, typeof(TourStarted), typeof(TourPositionReached), typeof(TourPositionReached));
    }

    static CommandScenario<object> Arrange(ReadBarrier barrier, ReadToHold readToHold)
    {
        var scenario = new CommandScenario<object>().EnableDecisionReads();
        scenario.Services.AddCue();
        scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(People.SignedInAs(People.Me)));
        scenario.Services.AddTransient<IViewerTours>(services => new HeldTours(services.GetRequiredService<IReadModels>(), barrier, readToHold));
        scenario.Services.AddTransient<IViewerTourProgress>(services => new HeldProgress(services.GetRequiredService<IReadModels>(), barrier, readToHold));
        return scenario;
    }

    static async Task ExecuteTogether(CommandScenario<object> scenario, object first, object second, Task? firstRead = null)
    {
        // Initialize the lazily built pipeline before racing the command executions.
        (await scenario.Validate(first)).ShouldBeSuccessful();
        var firstRequest = scenario.Execute(first);
        if (firstRead is not null)
        {
            await firstRead.WaitAsync(TimeSpan.FromSeconds(15));
        }

        var results = await Task.WhenAll(firstRequest, scenario.Execute(second));
        foreach (var result in results)
        {
            result.ShouldBeSuccessful();
        }
    }

    static async Task ShouldHaveRecorded(CommandScenario<object> scenario, params Type[] expected)
    {
        var recorded = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
        recorded.Select(@event => @event.Content.GetType()).ShouldEqual(expected);
    }

    enum ReadToHold
    {
        Tours,
        Progress,
        FirstToursAndProgress
    }

    sealed class ReadBarrier
    {
        readonly TaskCompletionSource _first = new(TaskCreationOptions.RunContinuationsAsynchronously);
        readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int _arrived;
        int _tourReads;

        public Task FirstRead => _first.Task;

        public bool IsFirstTourRead() => Interlocked.Increment(ref _tourReads) == 1;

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

    sealed class HeldTours(IReadModels readModels, ReadBarrier barrier, ReadToHold readToHold) : IViewerTours
    {
        public async Task<StartedTours> Of(ViewerSubject viewer)
        {
            var history = await new ViewerTours(readModels).Of(viewer);
            if (readToHold == ReadToHold.Tours || (readToHold == ReadToHold.FirstToursAndProgress && barrier.IsFirstTourRead()))
            {
                await barrier.WaitForBothReads();
            }
            return history;
        }
    }

    sealed class HeldProgress(IReadModels readModels, ReadBarrier barrier, ReadToHold readToHold) : IViewerTourProgress
    {
        public async Task<ViewerProgress> Of(ViewerSubject viewer)
        {
            var history = await new ViewerTourProgress(readModels).Of(viewer);
            if (readToHold != ReadToHold.Tours)
            {
                await barrier.WaitForBothReads();
            }
            return history;
        }
    }
}
#endif
