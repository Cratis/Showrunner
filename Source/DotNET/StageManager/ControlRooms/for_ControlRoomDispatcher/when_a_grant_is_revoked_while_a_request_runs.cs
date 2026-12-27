// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Threading.Channels;
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_a_grant_is_revoked_while_a_request_runs : a_control_room_with_grants
{
    TunnelFrame _answer;
    bool _revoked;
    ControlRoomGrantState _reported;
    TunnelFrame _next;

    async Task Because()
    {
        var started = new TaskCompletionSource();
        _cluster.ReadPodLog("shop", "web-1", string.Empty, Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return "never";
        });
        var tunnel = Channel.CreateUnbounded<TunnelFrame>();
        _reporter.Attach("shop/direct", tunnel.Writer);

        var running = Handle(GrantRequest(ControlRoomOperations.PodsLogs, "shop/web-1", ControlRoomJson.Write(new PodsLogsRequest("shop", "web-1"))));
        await started.Task;
        _revoked = await _store.Revoke(_controlRoom, "g-1", false, "plane", CancellationToken.None);
        _answer = await running;
        tunnel.Reader.TryRead(out var frame);
        _reported = ControlRoomJson.Read<ControlRoomGrantState>(frame.Payload);
        _grant.Status.State = ControlRoomGrantKinds.Active;
        _cluster.GetGrant(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((ControlRoomGrantResource)null);
        _next = await Handle(GrantRequest(ControlRoomOperations.PodsList, "shop", ControlRoomJson.Write(new PodsListRequest("shop")), requestId: "r-2"));
    }

    [Fact] void should_find_the_grant() => _revoked.ShouldBeTrue();
    [Fact] void should_stop_the_running_request() => _answer.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_delete_the_resource_so_what_was_minted_goes_with_it() => _cluster.Received(1).DeleteGrant(_grant, Arg.Any<CancellationToken>());
    [Fact] void should_tell_the_control_plane() => _reported.State.ShouldEqual(ControlRoomGrantKinds.Revoked);
    [Fact] void should_say_the_plane_revoked_it() => _reported.By.ShouldEqual("plane");
    [Fact] void should_refuse_the_next_request_as_revoked_even_when_the_resource_is_gone() => _next.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
}
#endif
