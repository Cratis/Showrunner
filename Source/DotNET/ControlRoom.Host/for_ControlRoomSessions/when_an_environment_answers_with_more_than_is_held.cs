// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_an_environment_answers_with_more_than_is_held : a_control_room_with_sessions
{
    ControlRoomAnswer _answer;

    async Task Because()
    {
        var session = Open();
        var sending = _sessions.Send("env-1", new("person", ControlRoomOperations.Status, string.Empty, default), CancellationToken.None);
        var sent = await session.Outbound.Reader.ReadAsync();
        var chunk = new byte[1024 * 1024];
        for (var index = 0; index < 5; index++)
        {
            session.Answer(new() { Kind = TunnelFrameKind.Response, RequestId = sent.RequestId, Payload = chunk });
        }

        _answer = await sending;
    }

    [Fact] void should_not_succeed() => _answer.Succeeded.ShouldBeFalse();
    [Fact] void should_say_the_answer_was_too_large() => _answer.ErrorCode.ShouldEqual(ControlRoomSession.AnswerTooLarge);
}
#endif
