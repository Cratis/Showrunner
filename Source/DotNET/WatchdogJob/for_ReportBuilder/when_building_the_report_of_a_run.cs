// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Operations.Alerts;
using Cratis.Showrunner.Operations.State;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.WatchdogJob.for_ReportBuilder;

public class when_building_the_report_of_a_run : Specification
{
    static readonly DateTimeOffset _started = new(2026, 12, 15, 21, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _seen = new(2026, 12, 15, 20, 0, 0, TimeSpan.Zero);

    WatchdogReport _completed = default!;
    WatchdogReport _failed = default!;

    void Because()
    {
        var confirmed = new Dictionary<string, Finding>
        {
            ["pod:shop/web:CrashLoopBackOff"] = new("pod:shop/web:CrashLoopBackOff", "web is crashing", AlertSeverity.Critical),
            ["volumes:summary:n2"] = new("volumes:summary:n2", "node summary unreadable", AlertSeverity.Warning)
        };

        // Only the first is open in the state: the second has not failed often enough to count.
        var state = AlertStateSnapshot.Empty with { FirstSeen = ImmutableDictionary<string, DateTimeOffset>.Empty.Add("pod:shop/web:CrashLoopBackOff", _seen) };
        _completed = ReportBuilder.Build(_started, _started.AddSeconds(30), null, confirmed, state, null);

        var previous = new WatchdogReport(_started.AddMinutes(-5), _started.AddMinutes(-5), null, _completed.Findings);
        _failed = ReportBuilder.Build(_started, _started.AddSeconds(30), new InvalidOperationException("could not read pods"), new Dictionary<string, Finding>(), AlertStateSnapshot.Empty, previous);
    }

    [Fact] void should_report_the_open_finding_with_when_it_was_first_seen() => _completed.Findings.ShouldContainOnly(new ReportedFinding("pod:shop/web:CrashLoopBackOff", "Critical", "web is crashing", _seen));
    [Fact] void should_be_completed_when_the_run_was() => _completed.Completed.ShouldBeTrue();
    [Fact] void should_not_be_completed_when_the_run_failed() => _failed.Completed.ShouldBeFalse();
    [Fact] void should_say_why_the_run_failed() => _failed.Failure.ShouldEqual("InvalidOperationException: could not read pods");
    [Fact] void should_keep_what_was_open_when_the_run_failed() => _failed.Findings.Count.ShouldEqual(1);
}
#endif
