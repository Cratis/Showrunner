// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomSessions;

public class when_a_channel_is_opened : a_control_room_with_sessions
{
    ControlRoomChannelOpening _opened;
    ControlRoomChannelOpening _refused;
    TunnelFrame _openFrame;
    TunnelFrame _stdin;
    TunnelFrame _cancel;
    List<ControlRoomChannelOutput> _output;
    string _closedWith;
    ControlRoomGrant _proof;
    ControlRoomChannelOpening _notConnected;

    async Task Because()
    {
        var session = Open();
        var opening = _sessions.OpenChannel("env-1", new("person", "g-1", "kubectl", "shop") { Actor = "claude-code", Session = "session-1" }, CancellationToken.None);
        _openFrame = await session.Outbound.Reader.ReadAsync();
        _proof = ControlRoomGrants.Verify(_openFrame.Grant, _signing, _openFrame.RequestId, "kubectl", "shop", _now);
        session.RouteChannel(new() { Kind = TunnelFrameKind.Opened, RequestId = _openFrame.RequestId, Channel = _openFrame.Channel });
        _opened = await opening;

        await _opened.Channel.Write(new byte[] { 1 });
        _stdin = await session.Outbound.Reader.ReadAsync();
        session.RouteChannel(new() { Kind = TunnelFrameKind.Data, RequestId = _openFrame.RequestId, Channel = _openFrame.Channel, Stream = "stdout", Payload = [65] });
        session.RouteChannel(new() { Kind = TunnelFrameKind.Error, RequestId = _openFrame.RequestId, Channel = _openFrame.Channel, ErrorCode = ControlRoomErrors.ChannelClosed, Final = true });
        _output = [];
        await foreach (var item in _opened.Channel.Output(CancellationToken.None))
        {
            _output.Add(item);
        }

        _closedWith = _opened.Channel.ClosedWith;

        var second = _sessions.OpenChannel("env-1", new("person", "g-1", "chronicle", "x"), CancellationToken.None);
        var frame = await session.Outbound.Reader.ReadAsync();
        session.RouteChannel(new() { Kind = TunnelFrameKind.Error, RequestId = frame.RequestId, Channel = frame.Channel, ErrorCode = ControlRoomErrors.CapabilityNotGranted, Final = true });
        _refused = await second;
        _notConnected = await _sessions.OpenChannel("env-9", new("person", "g-1", "chronicle", "x"), CancellationToken.None);
    }

    [Fact] void should_open_it() => _opened.Channel.ShouldNotBeNull();
    [Fact] void should_ask_with_an_open_frame() => _openFrame.Kind.ShouldEqual(TunnelFrameKind.Open);
    [Fact] void should_name_the_tool() => _openFrame.Operation.ShouldEqual("kubectl");
    [Fact] void should_sign_a_proof_that_names_the_grant() => _proof.GrantId.ShouldEqual("g-1");
    [Fact] void should_carry_the_agent_and_the_session() => (_proof.Actor, _proof.Session).ShouldEqual(("claude-code", "session-1"));
    [Fact] void should_send_what_the_holder_writes_as_stdin() => (_stdin.Kind, _stdin.Stream, _stdin.Channel).ShouldEqual((TunnelFrameKind.Data, "stdin", _openFrame.Channel));
    [Fact] void should_hand_over_what_the_tool_writes() => _output.Single().Stream.ShouldEqual("stdout");
    [Fact] void should_say_how_it_ended() => _closedWith.ShouldEqual(ControlRoomErrors.ChannelClosed);
    [Fact] void should_not_open_a_channel_the_environment_refuses() => _refused.Channel.ShouldBeNull();
    [Fact] void should_say_why_it_was_refused() => _refused.ErrorCode.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_say_when_the_environment_is_not_connected() => _notConnected.ErrorCode.ShouldEqual("not-connected");
}
#endif
