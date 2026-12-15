// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Findings;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogPublisher;

public class when_a_finding_appears_and_the_pass_is_repeated : given.a_publisher
{
    int _first;
    int _second;

    void Establish() => _report = WatchdogReportJson.Serialize(new WatchdogReport(
        _now.AddSeconds(-20),
        _now.AddSeconds(-10),
        null,
        [new ReportedFinding("pod:shop/web:CrashLoopBackOff", "Critical", "web is crashing", _now.AddHours(-1))]));

    async Task Because()
    {
        _first = await _publisher.PublishAsync(_settings, CancellationToken.None);

        // The next pass reads back what the first one remembered.
        _published = _applied.Single().Data[WatchdogPublished.Key];
        _second = await _publisher.PublishAsync(_settings, CancellationToken.None);
    }

    [Fact] void should_publish_the_finding_the_first_time() => _first.ShouldEqual(1);
    [Fact] void should_publish_nothing_the_second_time() => _second.ShouldEqual(0);
    [Fact] void should_append_it_to_the_outbox_of_the_event_store_addressed_to_the_operator() => (_outboxes.Opened.Single(), _outboxes.Appended.Single().Audience).ShouldEqual((("keldakraft", "Default"), "direct"));
    [Fact] void should_append_it_as_the_watchdog() => (_outboxes.Appended.Single().Source, _outboxes.Appended.Single().Payload.GetType()).ShouldEqual(("kelda", typeof(WatchdogFindingRaised)));
    [Fact] void should_name_the_fact_so_that_appending_it_again_is_appending_it_once() => _outboxes.Appended.Single().Key.StartsWith("kelda:raised:pod:shop/web:CrashLoopBackOff:", StringComparison.Ordinal).ShouldBeTrue();
}
#endif
