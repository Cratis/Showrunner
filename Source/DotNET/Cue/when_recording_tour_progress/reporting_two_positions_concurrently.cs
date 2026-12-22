// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.Progress.ReportTourPosition;
using Cratis.Showrunner.Cue.when_recording_tour_progress.given;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// Both reports succeed; each position is recorded, but the start is only recorded once.
/// </summary>
public class reporting_two_positions_concurrently : two_requests_reading_the_same_history
{
    ConcurrentRequests _race;

    protected override (object First, object Second) Requests => (new ReportTourPosition(Tour, "the-desk", 1), new ReportTourPosition(Tour, "the-desk", 2));

    async Task Because() => _race = await ConcurrentRequests.Execute(_scenario, _requests, _firstRead);

    [Fact] void should_accept_both_requests() => _race.Results.Select(result => result.IsSuccess).ShouldEqual(new[] { true, true });

    [Fact] void should_record_only_the_expected_events_in_order() => _race.Recorded.ShouldEqual(new[] { typeof(TourStarted), typeof(TourPositionReached), typeof(TourPositionReached) });
}
#endif
