// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_an_environment_opens_a_second_tunnel : a_control_room_with_sessions
{
    ControlRoomSession _first;
    ControlRoomSession _second;
    int _disconnected;

    void Because()
    {
        _sessions.Disconnected += _ => _disconnected++;
        _first = Open();
        _second = Open();
        _sessions.Close(_first);
    }

    [Fact] void should_close_the_first() => _first.Outbound.Reader.Completion.IsCompleted.ShouldBeTrue();
    [Fact] void should_keep_the_second() => _sessions.Get("env-1").ShouldNotBeNull();
    [Fact] void should_not_report_the_environment_as_gone_when_the_old_tunnel_closes() => _disconnected.ShouldEqual(0);
}
#endif
