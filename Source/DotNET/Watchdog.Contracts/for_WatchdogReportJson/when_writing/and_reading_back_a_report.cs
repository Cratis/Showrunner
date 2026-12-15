// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Report;

namespace Cratis.Showrunner.Watchdog.Contracts.for_WatchdogReportJson.when_writing;

public class and_reading_back_a_report : Specification
{
    static readonly DateTimeOffset _started = new(2026, 12, 15, 21, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _seen = new(2026, 12, 15, 20, 30, 0, TimeSpan.Zero);

    WatchdogReport? _result;

    void Because() => _result = WatchdogReportJson.Parse(WatchdogReportJson.Serialize(new WatchdogReport(
        _started,
        _started.AddSeconds(4),
        null,
        [new ReportedFinding("pod:shop/web:CrashLoopBackOff", "Critical", "web: CrashLoopBackOff (restarts: 7)", _seen)])));

    [Fact] void should_keep_when_it_started_and_completed() => Assert.Equal((_started, _started.AddSeconds(4)), (_result!.StartedAt, _result.CompletedAt));
    [Fact] void should_be_completed() => Assert.True(_result!.Completed);
    [Fact] void should_keep_the_finding() => Assert.Equal(new ReportedFinding("pod:shop/web:CrashLoopBackOff", "Critical", "web: CrashLoopBackOff (restarts: 7)", _seen), Assert.Single(_result!.Findings));
}
#endif
