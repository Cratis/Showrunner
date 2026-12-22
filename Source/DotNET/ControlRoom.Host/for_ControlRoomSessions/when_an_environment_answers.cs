// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_an_environment_answers : a_control_room_with_sessions
{
    ControlRoomAnswer _answer;
    TunnelFrame _sent;
    ControlRoomGrant _grant;

    async Task Because()
    {
        var session = Open();
        var sending = _sessions.Send("env-1", new("person", ControlRoomOperations.RestartDeployment, "shop/web", default), CancellationToken.None);
        _sent = await session.Outbound.Reader.ReadAsync();
        _grant = ControlRoomGrants.Verify(_sent.Grant, _signing, _sent.RequestId, _sent.Operation, "shop/web", _now);
        session.Answer(new() { Kind = TunnelFrameKind.Response, RequestId = _sent.RequestId, Payload = [1, 2] });
        session.Answer(new() { Kind = TunnelFrameKind.Response, RequestId = _sent.RequestId, Payload = [3], Final = true });
        _answer = await sending;
    }

    [Fact] void should_send_a_request() => _sent.Kind.ShouldEqual(TunnelFrameKind.Request);
    [Fact] void should_sign_a_grant_for_exactly_that_request() => _grant.Subject.ShouldEqual("person");
    [Fact] void should_succeed() => _answer.Succeeded.ShouldBeTrue();
    [Fact] void should_join_the_chunks_of_the_answer() => _answer.Payload.ToArray().ShouldEqual(new byte[] { 1, 2, 3 });
}
#endif
