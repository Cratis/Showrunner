// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Report;

namespace Cratis.Showrunner.Watchdog.Contracts.for_WatchdogReportJson.when_reading;

public class something_that_is_not_a_report : Specification
{
    [Fact] void should_find_nothing_in_no_text() => Assert.Null(WatchdogReportJson.Parse(null));
    [Fact] void should_find_nothing_in_broken_text() => Assert.Null(WatchdogReportJson.Parse("{ not json"));
    [Fact] void should_find_nothing_without_a_start_time() => Assert.Null(WatchdogReportJson.Parse("{\"findings\":[]}"));
    [Fact] void should_skip_a_finding_without_a_key() => Assert.Empty(WatchdogReportJson.Parse("{\"startedAt\":\"2026-12-15T21:00:00Z\",\"findings\":[{\"severity\":\"Warning\"}]}")!.Findings);
}
#endif
