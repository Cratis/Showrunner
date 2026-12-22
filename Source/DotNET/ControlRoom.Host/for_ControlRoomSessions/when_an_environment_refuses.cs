// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_an_environment_refuses : a_control_room_with_sessions
{
    ControlRoomAnswer _answer;

    async Task Because()
    {
        var session = Open();
        var sending = _sessions.Send("env-1", new("person", ControlRoomOperations.RestartDeployment, "shop/web", default), CancellationToken.None);
        var sent = await session.Outbound.Reader.ReadAsync();
        session.Answer(new() { Kind = TunnelFrameKind.Error, RequestId = sent.RequestId, ErrorCode = ControlRoomErrors.NotAllowed });
        _answer = await sending;
    }

    [Fact] void should_not_succeed() => _answer.Succeeded.ShouldBeFalse();
    [Fact] void should_carry_the_code_it_gave() => _answer.ErrorCode.ShouldEqual(ControlRoomErrors.NotAllowed);
}
#endif
