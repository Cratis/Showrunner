// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_sending_under_a_grant : a_control_room_with_sessions
{
    ControlRoomGrant _proof;

    async Task Because()
    {
        var session = Open();
        _ = _sessions.Send("env-1", new("person", "pods.logs", "shop/web", default) { GrantId = "g-1", Actor = "claude-code", Session = "session-1" }, CancellationToken.None);
        var sent = await session.Outbound.Reader.ReadAsync();
        _proof = ControlRoomGrants.Verify(sent.Grant, _signing, sent.RequestId, "pods.logs", "shop/web", _now);
    }

    [Fact] void should_sign_a_proof_that_is_good() => _proof.ShouldNotBeNull();
    [Fact] void should_name_the_grant() => _proof.GrantId.ShouldEqual("g-1");
    [Fact] void should_carry_the_person_and_the_agent_apart() => (_proof.Subject, _proof.Actor).ShouldEqual(("person", "claude-code"));
    [Fact] void should_carry_the_session() => _proof.Session.ShouldEqual("session-1");
}
#endif
