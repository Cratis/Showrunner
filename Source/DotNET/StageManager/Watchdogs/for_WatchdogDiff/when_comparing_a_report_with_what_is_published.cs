// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Findings;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogDiff;

public class when_comparing_a_report_with_what_is_published : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 15, 21, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _seen = _now.AddHours(-1);
    static readonly TimeSpan _interval = TimeSpan.FromMinutes(5);

    static ReportedFinding Crash => new("pod:shop/web:CrashLoopBackOff", "Critical", "web is crashing", _seen);

    static WatchdogReport Completed(params ReportedFinding[] findings) => new(_now.AddSeconds(-20), _now.AddSeconds(-10), null, findings);

    IReadOnlyList<WatchdogFact> _first = [];
    IReadOnlyList<WatchdogFact> _again = [];
    IReadOnlyList<WatchdogFact> _afterRecovery = [];
    IReadOnlyList<WatchdogFact> _whenHealthy = [];
    IReadOnlyList<WatchdogFact> _firstRun = [];
    IReadOnlyList<WatchdogFact> _secondRun = [];

    void Because()
    {
        var (first, published) = WatchdogDiff.Compute("kelda", Completed(Crash), WatchdogPublished.Announced, _now, _interval);
        var (again, stillPublished) = WatchdogDiff.Compute("kelda", Completed(Crash), published, _now.AddMinutes(5), _interval);
        var (recovered, _) = WatchdogDiff.Compute("kelda", Completed(), stillPublished, _now.AddMinutes(10), _interval);
        (_whenHealthy, _) = WatchdogDiff.Compute("kelda", Completed(), WatchdogPublished.Announced, _now, _interval);
        var (firstRun, afterFirstRun) = WatchdogDiff.Compute("kelda", Completed(), WatchdogPublished.Nothing, _now, _interval);
        (_secondRun, _) = WatchdogDiff.Compute("kelda", Completed(), afterFirstRun, _now.AddMinutes(5), _interval);
        _firstRun = firstRun;
        _first = first;
        _again = again;
        _afterRecovery = recovered;
    }

    [Fact] void should_publish_a_new_finding_once() => _first.Select(fact => fact.Payload).ShouldContainOnly(new WatchdogFindingRaised("kelda", Crash.Key, "Critical", "web is crashing", _seen));
    [Fact] void should_publish_nothing_while_it_stays_open() => _again.ShouldBeEmpty();
    [Fact] void should_publish_the_recovery_when_it_is_gone() => _afterRecovery.Select(fact => fact.Payload).ShouldContainOnly(new WatchdogFindingRecovered("kelda", Crash.Key, _seen, _now.AddSeconds(-10)));
    [Fact] void should_publish_nothing_for_a_healthy_environment() => _whenHealthy.ShouldBeEmpty();
    [Fact] void should_announce_that_the_first_completed_run_is_healthy() => _firstRun.Select(fact => fact.Payload).ShouldContainOnly(new WatchdogStatusChanged("kelda", WatchdogDiff.Healthy, "the last run completed", _now));
    [Fact] void should_announce_it_only_once() => _secondRun.ShouldBeEmpty();
}
#endif
