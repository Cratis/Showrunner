// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting.for_ControlRoomGrantMirror;

public class when_an_environment_reports_its_grants : Specification
{
    ControlRoomGrantMirror _mirror;
    IControlRoomGrantLedger _ledger;
    List<(string Id, ControlRoomGrantRevoked Event)> _revoked;

    static ControlRoomGrantView Grant(string id, string environment = "env-1", string state = ControlRoomGrantKinds.Active, bool writeRevoked = false) =>
        new(id, environment, "session", "s-1", "claude-code", "person", [], null, DateTimeOffset.UtcNow, "person", string.Empty, "why", state, writeRevoked, string.Empty, null);

    static ControlRoomGrantState State(string id, string state, string by = "environment", bool writeRevoked = false) => new(id, state, writeRevoked, by, null, null);

    async Task Because()
    {
        _ledger = Substitute.For<IControlRoomGrantLedger>();
        _revoked = [];
        _ledger.When(_ => _.Append(Arg.Any<string>(), Arg.Any<object>())).Do(call => _revoked.Add((call.ArgAt<string>(0), (ControlRoomGrantRevoked)call.ArgAt<object>(1))));
        _ledger.Find("deleted").Returns(Grant("deleted"));
        _ledger.Find("expired").Returns(Grant("expired"));
        _ledger.Find("elsewhere").Returns(Grant("elsewhere", "env-2"));
        _ledger.Find("already-revoked").Returns(Grant("already-revoked", state: ControlRoomGrantKinds.Revoked));
        _ledger.Find("write").Returns(Grant("write"));
        _ledger.Find("unknown").Returns((ControlRoomGrantView)null);
        _ledger.ActiveFor("env-1").Returns([Grant("kept"), Grant("dropped")]);
        _mirror = new(Substitute.For<IControlRoomSessions>(), _ledger, Substitute.For<ILogger<ControlRoomGrantMirror>>());

        await _mirror.Take("env-1", State("deleted", ControlRoomGrantKinds.Revoked, "environment"));
        await _mirror.Take("env-1", State("expired", ControlRoomGrantKinds.Expired, "expiry"));
        await _mirror.Take("env-1", State("elsewhere", ControlRoomGrantKinds.Revoked));
        await _mirror.Take("env-1", State("already-revoked", ControlRoomGrantKinds.Revoked));
        await _mirror.Take("env-1", State("write", ControlRoomGrantKinds.Active, "plane", true));
        await _mirror.Take("env-1", State("unknown", ControlRoomGrantKinds.Revoked));
        await _mirror.Take("env-1", State("kept", ControlRoomGrantKinds.Active));
        await _mirror.Take("env-1", new ControlRoomGrantSet([State("kept", ControlRoomGrantKinds.Active)]));
    }

    [Fact] void should_record_a_grant_the_owner_deleted_as_revoked_by_the_environment() => _revoked.Count(_ => _.Id == "deleted" && _.Event.Scope == "all" && _.Event.RevokedBy == "environment").ShouldEqual(1);
    [Fact] void should_record_an_expired_grant_as_ended_by_its_time() => _revoked.Count(_ => _.Id == "expired" && _.Event.RevokedBy == "expiry").ShouldEqual(1);
    [Fact] void should_not_take_the_word_of_an_environment_about_another_environments_grant() => _revoked.Where(_ => _.Id == "elsewhere").ShouldBeEmpty();
    [Fact] void should_not_record_a_revocation_twice() => _ledger.DidNotReceive().Append("already-revoked", Arg.Any<object>());
    [Fact] void should_record_that_only_write_was_revoked() => _revoked.Count(_ => _.Id == "write" && _.Event.Scope == "write").ShouldEqual(1);
    [Fact] void should_ignore_a_grant_it_does_not_know() => _revoked.Where(_ => _.Id == "unknown").ShouldBeEmpty();
    [Fact] void should_leave_an_active_grant_alone() => _revoked.Where(_ => _.Id == "kept").ShouldBeEmpty();
    [Fact] void should_revoke_a_grant_that_the_environment_dropped_after_a_reconnect() => _revoked.Count(_ => _.Id == "dropped" && _.Event.Scope == "all" && _.Event.RevokedBy == "environment").ShouldEqual(1);
}
#endif
