// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Systems;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_SystemsDiff;

public class when_computing : Specification
{
    static readonly LobbyDetected _lobby = new("https://app.example", "app.lobby", true);

    IReadOnlyList<WatchdogFact> _first = [];
    IReadOnlyList<WatchdogFact> _unchanged = [];
    IReadOnlyList<WatchdogFact> _gone = [];
    DetectedSystems _firstState = DetectedSystems.None;
    DetectedSystems _goneState = DetectedSystems.None;
    IReadOnlyList<WatchdogFact> _back = [];

    void Because()
    {
        (_first, _firstState) = SystemsDiff.Compute(new(_lobby, true), DetectedSystems.None);
        _unchanged = SystemsDiff.Compute(new(_lobby, true), _firstState).Facts;
        (_gone, _goneState) = SystemsDiff.Compute(DetectedSystems.None, _firstState);
        _back = SystemsDiff.Compute(new(_lobby, true), _goneState).Facts;
    }

    [Fact] void should_publish_what_appeared() => _first.Select(fact => fact.Payload).ShouldMatch(payloads => payloads.OfType<LobbyDetected>().Single() == _lobby && payloads.OfType<IdentityDetected>().Count() == 1);
    [Fact] void should_publish_nothing_when_nothing_changed() => _unchanged.ShouldBeEmpty();
    [Fact] void should_publish_what_went_away() => _gone.Select(fact => fact.Payload.GetType()).ShouldContainOnly(typeof(LobbyNoLongerDetected), typeof(IdentityNoLongerDetected));
    [Fact] void should_not_take_what_comes_back_for_what_was_published_before() => _back.Select(fact => fact.IdempotencyKey).Intersect(_first.Select(fact => fact.IdempotencyKey)).ShouldBeEmpty();
}
#endif
