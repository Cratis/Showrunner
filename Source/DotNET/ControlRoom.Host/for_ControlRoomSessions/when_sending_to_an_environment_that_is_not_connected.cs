// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_sending_to_an_environment_that_is_not_connected : a_control_room_with_sessions
{
    ControlRoomAnswer _answer;

    async Task Because() => _answer = await _sessions.Send("nowhere", new("person", ControlRoomOperations.Status, string.Empty, default), CancellationToken.None);

    [Fact] void should_not_succeed() => _answer.Succeeded.ShouldBeFalse();
    [Fact] void should_say_it_is_not_connected() => _answer.ErrorCode.ShouldEqual("not-connected");
}
#endif
