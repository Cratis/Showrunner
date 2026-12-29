// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;
using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomGrantStore;

public class when_a_revoke_status_write_conflicts : a_control_room_with_grants
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_retry_against_fresh_status(bool writeOnly)
    {
        var latest = Resource();
        latest.Metadata.ResourceVersion = "2";
        latest.Status.SeenProofs.Add("recent-request", _now.AddMinutes(1));
        _cluster.GetGrant("shop", "g-1", Arg.Any<CancellationToken>()).Returns(_grant, latest);
        _cluster.UpdateGrantStatus(_grant, Arg.Any<CancellationToken>()).Returns(Task.FromException(Conflict()));

        var revoked = await _store.Revoke(_controlRoom, "g-1", writeOnly, "plane", CancellationToken.None);

        revoked.ShouldBeTrue();
        await _cluster.Received(1).UpdateGrantStatus(Arg.Is<ControlRoomGrantResource>(_ =>
            _.Metadata.ResourceVersion == "2" && _.Status.SeenProofs.ContainsKey("recent-request") &&
            _.Status.State == (writeOnly ? ControlRoomGrantKinds.Active : ControlRoomGrantKinds.Revoked) &&
            _.Status.WriteRevoked == writeOnly), Arg.Any<CancellationToken>());
        await _cluster.Received(writeOnly ? 0 : 1).DeleteGrant(latest, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_only_succeed_without_a_status_write_if_the_whole_grant_is_deleted(bool writeOnly)
    {
        var attempts = 0;
        _cluster.UpdateGrantStatus(Arg.Any<ControlRoomGrantResource>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException(++attempts <= 5 ? Conflict() : new InvalidOperationException()));
        var revoked = false;

        var failure = await Catch.Exception(async () => revoked = await _store.Revoke(_controlRoom, "g-1", writeOnly, "plane", CancellationToken.None));

        attempts.ShouldEqual(3);
        revoked.ShouldEqual(!writeOnly);
        if (writeOnly)
        {
            failure.ShouldBeOfExactType<HttpOperationException>();
        }
        else
        {
            failure.ShouldBeNull();
        }

        await _cluster.Received(writeOnly ? 0 : 1).DeleteGrant(Arg.Any<ControlRoomGrantResource>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_only_count_a_disappeared_grant_as_a_whole_revocation(bool writeOnly)
    {
        _cluster.GetGrant("shop", "g-1", Arg.Any<CancellationToken>()).Returns(_grant, (ControlRoomGrantResource)null);
        _cluster.UpdateGrantStatus(_grant, Arg.Any<CancellationToken>()).Returns(Task.FromException(Conflict()));

        var revoked = await _store.Revoke(_controlRoom, "g-1", writeOnly, "plane", CancellationToken.None);

        revoked.ShouldEqual(!writeOnly);
    }

    static HttpOperationException Conflict()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.Conflict);
        return new() { Response = new(response, string.Empty) };
    }
}
#endif
