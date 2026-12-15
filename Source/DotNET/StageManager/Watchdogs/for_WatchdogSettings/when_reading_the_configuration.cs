// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogSettings;

public class when_reading_the_configuration : Specification
{
    static WatchdogSettings Read(params (string Key, string Value)[] values) => WatchdogSettings.From(
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(entry => $"Watchdog:{entry.Key}", entry => (string?)entry.Value)).Build(),
        "showrunner");

    WatchdogSettings _nothing = default!;
    WatchdogSettings _configured = default!;
    WatchdogSettings _wrong = default!;

    void Because()
    {
        _nothing = Read();
        _configured = Read(("Enabled", "true"), ("Interval", "10m"), ("Checks", "pods, nodes"), ("Production", "keldakraft/chronicle"), ("EventStore", "keldakraft"));
        _wrong = Read(("Enabled", "true"), ("Interval", "90s"), ("Production", "chronicle"), ("Checks", "pods,pbm-backups,public-urls"));
    }

    [Fact] void should_be_off_by_default() => _nothing.Enabled.ShouldBeFalse();
    [Fact] void should_run_every_five_minutes_by_default() => _nothing.Interval.ShouldEqual(TimeSpan.FromMinutes(5));
    [Fact] void should_run_the_checks_that_need_only_the_cluster_by_default() => _nothing.Checks.ShouldContainOnly("pods", "nodes", "volumes", "certificates");
    [Fact] void should_publish_nothing_by_default() => _nothing.Reporting.ShouldBeNull();
    [Fact] void should_have_no_problems_by_default() => _nothing.Problems.ShouldBeEmpty();
    [Fact] void should_run_in_the_namespace_of_the_operator() => (_nothing.Namespace, _nothing.Name).ShouldEqual(("showrunner", "showrunner"));
    [Fact] void should_read_the_interval() => _configured.Interval.ShouldEqual(TimeSpan.FromMinutes(10));
    [Fact] void should_read_the_checks() => _configured.Checks.ShouldContainOnly("pods", "nodes");
    [Fact] void should_read_where_to_publish() => _configured.Reporting.ShouldEqual(new WatchdogReporting("keldakraft", "chronicle", "keldakraft", "Default", string.Empty));
    [Fact] void should_refuse_a_check_the_job_cannot_run_without_more_settings() => _wrong.Problems.ShouldContain(problem => problem.Contains("'pbm-backups'", StringComparison.Ordinal));
    [Fact] void should_refuse_the_public_urls_check_without_addresses() => _wrong.Problems.ShouldContain(problem => problem.Contains("PublicUrls", StringComparison.Ordinal));
    [Fact] void should_accept_the_checks_that_need_nothing_more() => _configured.Problems.ShouldBeEmpty();
    [Fact] void should_report_an_interval_a_schedule_cannot_say() => _wrong.Problems.ShouldContain(problem => problem.Contains("Interval", StringComparison.Ordinal));
    [Fact] void should_report_a_production_that_is_not_namespace_and_name() => _wrong.Problems.ShouldContain(problem => problem.Contains("Production", StringComparison.Ordinal));
}
#endif
