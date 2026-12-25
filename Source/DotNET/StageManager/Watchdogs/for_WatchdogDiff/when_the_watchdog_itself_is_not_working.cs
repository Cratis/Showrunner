// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Findings;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogDiff;

public class when_the_watchdog_itself_is_not_working : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 15, 21, 0, 0, TimeSpan.Zero);
    static readonly TimeSpan _interval = TimeSpan.FromMinutes(5);
    static readonly ReportedFinding _open = new("pod:shop/web:CrashLoopBackOff", "Critical", "web is crashing", _now.AddHours(-1));

    IReadOnlyList<WatchdogFact> _failed = [];
    IReadOnlyList<WatchdogFact> _failedAgain = [];
    IReadOnlyList<WatchdogFact> _silent = [];
    IReadOnlyList<WatchdogFact> _working = [];

    void Because()
    {
        var (_, withFinding) = WatchdogDiff.Compute("kelda", new WatchdogReport(_now.AddMinutes(-10), _now.AddMinutes(-9), null, [_open]), WatchdogPublished.Announced, _now.AddMinutes(-9), _interval);

        // The run after it did not complete. It carries the open findings of the run before, as the job does.
        var failedReport = new WatchdogReport(_now.AddMinutes(-1), null, "ClusterReadException: could not read pods", [_open]);
        var (failed, afterFailure) = WatchdogDiff.Compute("kelda", failedReport, withFinding, _now, _interval);
        (_failedAgain, _) = WatchdogDiff.Compute("kelda", failedReport, afterFailure, _now.AddMinutes(1), _interval);
        _failed = failed;

        var staleReport = new WatchdogReport(_now.AddMinutes(-30), _now.AddMinutes(-30), null, [_open]);
        (_silent, var whileSilent) = WatchdogDiff.Compute("kelda", staleReport, withFinding, _now, _interval);

        // A completed run after the silence is a change back to working.
        (_working, _) = WatchdogDiff.Compute("kelda", new WatchdogReport(_now.AddSeconds(-20), _now.AddSeconds(-10), null, [_open]), whileSilent, _now, _interval);
    }

    [Fact] void should_say_that_it_is_failing_and_why() => _failed.Select(fact => fact.Payload).ShouldContainOnly(new WatchdogStatusChanged("kelda", "Failing", "ClusterReadException: could not read pods", _now));
    [Fact] void should_not_resolve_the_findings_it_could_not_look_at() => _failed.Select(fact => fact.Payload).ShouldNotContain(payload => payload is WatchdogFindingRecovered);
    [Fact] void should_say_it_once() => _failedAgain.ShouldBeEmpty();
    [Fact] void should_say_that_it_is_silent_after_three_intervals() => _silent.Select(fact => fact.Payload).OfType<WatchdogStatusChanged>().Single().Status.ShouldEqual("Silent");
    [Fact] void should_say_that_it_works_again() => _working.Select(fact => fact.Payload).OfType<WatchdogStatusChanged>().Single().Status.ShouldEqual("Healthy");
}
#endif
