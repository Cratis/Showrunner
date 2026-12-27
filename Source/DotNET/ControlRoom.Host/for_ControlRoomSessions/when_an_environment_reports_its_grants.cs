// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_an_environment_reports_its_grants : a_control_room_with_sessions
{
    string _environment;
    ControlRoomGrantState _state;
    ControlRoomGrantSet _set;
    int _states;
    int _sets;

    void Because()
    {
        _sessions.GrantStateReported += (environment, state) =>
        {
            _environment = environment;
            _state = state;
            _states++;
        };
        _sessions.GrantsReported += (_, set) =>
        {
            _set = set;
            _sets++;
        };

        _sessions.ReportGrants("env-1", new() { Kind = TunnelFrameKind.GrantState, Payload = ControlRoomJson.Write(new ControlRoomGrantState("g-1", ControlRoomGrantKinds.Revoked, false, "environment", null, null)) });
        _sessions.ReportGrants("env-1", new() { Kind = TunnelFrameKind.GrantState, Payload = ControlRoomJson.Write(new ControlRoomGrantSet([new("g-2", ControlRoomGrantKinds.Active, false, "environment", null, null)])) });
        _sessions.ReportGrants("env-1", new() { Kind = TunnelFrameKind.GrantState, Payload = [1, 2, 3] });
    }

    [Fact] void should_say_which_environment_reported() => _environment.ShouldEqual("env-1");
    [Fact] void should_raise_a_change_of_state() => _state.State.ShouldEqual(ControlRoomGrantKinds.Revoked);
    [Fact] void should_raise_a_change_once() => _states.ShouldEqual(1);
    [Fact] void should_raise_the_whole_set() => _set.Grants.Single().GrantId.ShouldEqual("g-2");
    [Fact] void should_raise_a_set_once() => _sets.ShouldEqual(1);
}
#endif
