// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_disconnecting_an_environment : a_control_room_with_sessions
{
    ControlRoomSession _session;
    bool _wasConnected;
    bool _wasNotConnected;
    int _disconnected;

    void Because()
    {
        _sessions.Disconnected += _ => _disconnected++;
        _session = Open();
        _wasConnected = _sessions.Disconnect("env-1");
        _wasNotConnected = _sessions.Disconnect("env-1");
    }

    [Fact] void should_say_it_was_connected() => _wasConnected.ShouldBeTrue();
    [Fact] void should_close_its_tunnel() => _session.Outbound.Reader.Completion.IsCompleted.ShouldBeTrue();
    [Fact] void should_forget_it() => _sessions.Get("env-1").ShouldBeNull();
    [Fact] void should_report_it_gone_once() => _disconnected.ShouldEqual(1);
    [Fact] void should_say_it_was_not_connected_the_second_time() => _wasNotConnected.ShouldBeFalse();
}
#endif
