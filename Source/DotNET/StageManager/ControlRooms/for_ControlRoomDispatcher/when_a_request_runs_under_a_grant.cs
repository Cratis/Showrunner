// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_a_request_runs_under_a_grant : a_control_room_with_grants
{
    TunnelFrame _list;
    TunnelFrame _logs;
    ControlRoomTextAnswer _answer;

    async Task Because()
    {
        _list = await Handle(GrantRequest(ControlRoomOperations.PodsList, "shop", ControlRoomJson.Write(new PodsListRequest("shop")), requestId: "r-1"));
        _logs = await Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", ControlRoomJson.Write(new PodsLogsRequest("shop", "web-1")), requestId: "r-2"));
        _answer = ControlRoomJson.Read<ControlRoomTextAnswer>(_logs.Payload);
    }

    [Fact] void should_run_a_typed_read() => _list.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_run_a_read_of_a_log() => _logs.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_mask_the_password_of_a_connection_string_in_the_log() => _answer.Text.ShouldNotContain("hunter2pass");
    [Fact] void should_mask_a_token_in_the_log() => _answer.Text.ShouldNotContain("abc123.def456");
    [Fact] void should_say_how_many_values_it_masked() => _answer.Redacted.ShouldEqual(2);
    [Fact] void should_keep_the_rest_of_the_log() => _answer.Text.ShouldContain("start");
    [Fact] void should_audit_every_request() => _cluster.Received(2).RecordGrantEvent(_grant, "Normal", "Request", Arg.Any<string>(), Arg.Any<CancellationToken>());
    [Fact] void should_name_the_session_and_the_agent_in_the_audit() => _cluster.Received().RecordGrantEvent(_grant, Arg.Any<string>(), Arg.Any<string>(), Arg.Is<string>(_ => _.Contains("session=session-1") && _.Contains("agent=") && !_.Contains("claude-code")), Arg.Any<CancellationToken>());
    [Fact] void should_remember_when_the_grant_was_used() => _grant.Status.LastUsed.ShouldEqual(_now);
}
#endif
