// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomGrantStore;

public class when_a_revoke_status_write_fails : a_control_room_with_grants
{
    bool _stoppedBeforeStatusWrite;
    Exception _failure;
    TunnelFrame _next;

    async Task Because()
    {
        using var running = new CancellationTokenSource();
        using var registration = _registry.Register(ControlRoomGrantRegistry.KeyOf("shop", "g-1"), false, running);
        _cluster.GetGrant("shop", "g-1", Arg.Any<CancellationToken>()).Returns(_ => Resource());
        _cluster.UpdateGrantStatus(Arg.Is<ControlRoomGrantResource>(_ => _.Status.State == ControlRoomGrantKinds.Revoked), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _stoppedBeforeStatusWrite = running.IsCancellationRequested;
            return Task.FromException(new InvalidOperationException());
        });

        _failure = await Catch.Exception(() => _store.Revoke(_controlRoom, "g-1", false, "plane", CancellationToken.None));
        _next = await Handle(GrantRequest(ControlRoomOperations.PodsList, "shop", ControlRoomJson.Write(new PodsListRequest("shop"))));
    }

    [Fact] void should_stop_running_work_before_writing_status() => _stoppedBeforeStatusWrite.ShouldBeTrue();
    [Fact] void should_refuse_further_work_even_while_the_stored_grant_is_active() => _next.ErrorCode.ShouldEqual(ControlRoomErrors.GrantRevoked);
    [Fact] void should_propagate_the_status_failure() => _failure.ShouldBeOfExactType<InvalidOperationException>();
}
#endif
