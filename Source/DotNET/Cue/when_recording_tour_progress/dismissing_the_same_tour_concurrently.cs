// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.Progress.DismissTour;
using Cratis.Showrunner.Cue.when_recording_tour_progress.given;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// Both dismissals succeed and one dismissal is recorded.
/// </summary>
public class dismissing_the_same_tour_concurrently : two_requests_reading_the_same_history
{
    ConcurrentRequests _race;

    protected override (object First, object Second) Requests => (new DismissTour(Tour), new DismissTour(Tour));

    async Task Because() => _race = await ConcurrentRequests.Execute(_scenario, _requests, _firstRead);

    [Fact] void should_accept_both_requests() => _race.Results.Select(result => result.IsSuccess).ShouldEqual(new[] { true, true });

    [Fact] void should_record_only_the_expected_events_in_order() => _race.Recorded.ShouldEqual(new[] { typeof(TourDismissed) });
}
#endif
