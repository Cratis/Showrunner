// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink;

public class when_the_connection_cannot_be_read : a_sink
{
    Exception _exception;

    async Task Because() => _exception = await Catch.Exception(async () => await _sink.PublishAsync(_understudy, _fact, CancellationToken.None));

    [Fact] void should_say_so_so_the_fact_is_published_again_later() => _exception.ShouldBeOfExactType<InvalidOperationException>();
    [Fact] void should_append_nothing() => _outboxes.Appended.ShouldBeEmpty();
}
#endif
