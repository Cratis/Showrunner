// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Threading.Channels;
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_owner_deletes_a_grant_with_kubectl : a_control_room_with_grants
{
    TunnelFrame _answer;
    ControlRoomGrantState _reported;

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
        _store.Deleted(_controlRoom, _grant);
        _answer = await running;
        tunnel.Reader.TryRead(out var frame);
        _reported = ControlRoomJson.Read<ControlRoomGrantState>(frame.Payload);
    }

    [Fact] void should_stop_what_runs_under_it_at_once() => _answer.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_tell_the_control_plane_it_is_revoked() => _reported.State.ShouldEqual(ControlRoomGrantKinds.Revoked);
    [Fact] void should_say_the_environment_did_it() => _reported.By.ShouldEqual("environment");
}
#endif
