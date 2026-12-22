// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_sending_down_a_tunnel_that_closes : a_control_room_with_sessions
{
    ControlRoomAnswer _answer;

    async Task Because()
    {
        var session = Open();
        session.Outbound.Writer.TryComplete();
        _answer = await _sessions.Send("env-1", new("person", ControlRoomOperations.Status, string.Empty, ReadOnlyMemory<byte>.Empty), CancellationToken.None);
    }

    [Fact] void should_say_it_is_not_connected() => _answer.ErrorCode.ShouldEqual(ControlRoomAnswer.NotConnected.ErrorCode);
}
#endif
