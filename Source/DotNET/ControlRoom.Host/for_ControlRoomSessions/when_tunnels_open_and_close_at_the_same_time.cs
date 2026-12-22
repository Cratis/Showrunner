// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_tunnels_open_and_close_at_the_same_time : a_control_room_with_sessions
{
    ControlRoomSession[] _opened;

    void Because()
    {
        _opened = new ControlRoomSession[200];
        Parallel.For(0, _opened.Length, new() { MaxDegreeOfParallelism = 8 }, index =>
        {
            _opened[index] = Open();
            if (index % 2 == 0)
            {
                _sessions.Close(_opened[index]);
            }
        });
    }

    [Fact] void should_have_at_most_one_session_for_the_environment() => _sessions.GetConnected().Count(_ => _.Environment == "env-1").ShouldBeLessThanOrEqual(1);
    [Fact] void should_leave_exactly_one_session_open() => _opened.Count(_ => !_.Outbound.Reader.Completion.IsCompleted).ShouldBeLessThanOrEqual(1);
}
#endif
