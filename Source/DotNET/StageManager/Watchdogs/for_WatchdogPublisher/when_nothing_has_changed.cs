// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogPublisher;

public class when_nothing_has_changed : given.a_publisher
{
    int _count;

    void Establish() => _report = WatchdogReportJson.Serialize(new WatchdogReport(_now.AddSeconds(-20), _now.AddSeconds(-10), null, []));

    async Task Because() => _count = await _publisher.PublishAsync(_settings, CancellationToken.None);

    [Fact] void should_publish_nothing() => _count.ShouldEqual(0);
    [Fact] void should_not_open_a_connection_to_chronicle() => _outboxes.Opened.ShouldBeEmpty();
    [Fact] void should_not_write_anything_down() => _applied.ShouldBeEmpty();
}
#endif
