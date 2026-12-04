// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink;

public class when_the_understudy_reports_nowhere : a_sink
{
    protected override UnderstudyReporting? Reporting => null;

    async Task Because() => await _sink.PublishAsync(_understudy, _fact, CancellationToken.None);

    [Fact] void should_open_nothing() => _outboxes.Opened.ShouldBeEmpty();
    [Fact] void should_append_nothing() => _outboxes.Appended.ShouldBeEmpty();
}
#endif
