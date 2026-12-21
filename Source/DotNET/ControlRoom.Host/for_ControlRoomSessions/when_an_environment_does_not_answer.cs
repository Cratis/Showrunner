// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_an_environment_does_not_answer : a_control_room_with_sessions
{
    ControlRoomAnswer _answer;
    TunnelFrame _cancel;

    async Task Because()
    {
        var session = Open();
        _answer = await _sessions.Send("env-1", new("person", ControlRoomOperations.Status, string.Empty, default) { Timeout = TimeSpan.FromMilliseconds(100) }, CancellationToken.None);
        await session.Outbound.Reader.ReadAsync();
        _cancel = await session.Outbound.Reader.ReadAsync();
    }

    [Fact] void should_time_out() => _answer.ErrorCode.ShouldEqual("timeout");
    [Fact] void should_tell_the_environment_to_stop() => _cancel.Kind.ShouldEqual(TunnelFrameKind.Cancel);
}
#endif
