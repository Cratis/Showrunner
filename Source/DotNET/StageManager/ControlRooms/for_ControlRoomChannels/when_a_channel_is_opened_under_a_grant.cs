// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Threading.Channels;
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomChannels;

public class when_a_channel_is_opened_under_a_grant : a_control_room_with_grants
{
    ControlRoomChannels _channels;
    a_tool_session _session;
    Channel<TunnelFrame> _outgoing;
    List<TunnelFrame> _frames;
    TunnelFrame _opened;
    TunnelFrame _closed;
    TunnelFrame _writeRefused;
    TunnelFrame _replayRefused;
    TunnelFrame _noTools;
    TunnelFrame _replayed;
    TunnelFrame _noGrantForTool;

    TunnelFrame Open(string tool, ControlRoomOpenChannel open, string id, string grantId = "g-1")
    {
        var payload = ControlRoomJson.Write(open);
        return new()
        {
            Kind = TunnelFrameKind.Open,
            RequestId = id,
            Operation = tool,
            Payload = payload,
            Grant = ControlRoomGrants.Sign(new("person", id, tool, open.Target, _now.AddMinutes(1), PayloadDigest: ControlRoomGrants.Digest(payload), GrantId: grantId, Actor: "claude-code", Session: "session-1"), _controlPlane)
        };
    }

    async Task<TunnelFrame> Next()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        return await _outgoing.Reader.ReadAsync(timeout.Token);
    }

    async Task Because()
    {
        _session = new();
        _toolRunner.Available.Returns(true);
        _toolRunner.Start(Arg.Any<ControlRoom>(), Arg.Any<ControlRoomGrantResource>(), Arg.Any<string>(), Arg.Any<ControlRoomOpenChannel>(), Arg.Any<CancellationToken>()).Returns(_session);
        _channels = new(_store, _registry, _toolRunner, _time, Microsoft.Extensions.Logging.Abstractions.NullLogger<ControlRoomChannels>.Instance);
        _outgoing = Channel.CreateUnbounded<TunnelFrame>();
        _controlRoom.Spec.Capabilities = [new() { Capability = "k8s.*" }, new() { Capability = "chronicle.*" }, new() { Capability = "pods.*" }];
        Hold(Resource(ControlRoomGrantKinds.Active, null, new ControlRoomGrantedCapability("k8s.read", "shop"), new ControlRoomGrantedCapability("chronicle.read")));

        var open = Open(ControlRoomChannelTools.Kubectl, new("shop"), "c-1");
        await _channels.Handle(_controlRoom, open, _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        _opened = await Next();

        _session.Say("stdout", "pod/web-1");
        _frames = [await Next()];
        await _channels.Handle(_controlRoom, new() { Kind = TunnelFrameKind.Data, RequestId = "c-1", Channel = "c-1", Stream = "stdin", Payload = [1, 2] }, _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        await _channels.Handle(_controlRoom, new() { Kind = TunnelFrameKind.Resize, RequestId = "c-1", Channel = "c-1", Payload = ControlRoomJson.Write(new { rows = 40, columns = 120 }) }, _controlPlane, null, _outgoing.Writer, CancellationToken.None);

        // Revoking the grant closes the open channel.
        await _store.Revoke(_controlRoom, "g-1", false, "plane", CancellationToken.None);
        _closed = await Next();

        var readGrant = Resource(ControlRoomGrantKinds.Active, null, new ControlRoomGrantedCapability("k8s.read", "shop"), new ControlRoomGrantedCapability("chronicle.read"));
        readGrant.Metadata.Name = "g-2";
        Hold(readGrant);
        await _channels.Handle(_controlRoom, Open(ControlRoomChannelTools.Kubectl, new("shop", Write: true), "c-2", grantId: "g-2"), _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        _writeRefused = await Next();
        await _channels.Handle(_controlRoom, Open(ControlRoomChannelTools.Chronicle, new("observers/Orders", false, ["observers", "replay", "Orders"]), "c-3", grantId: "g-2"), _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        _replayRefused = await Next();
        await _channels.Handle(_controlRoom, Open(ControlRoomChannelTools.Mongosh, new("shop"), "c-4", grantId: "g-2"), _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        _noGrantForTool = await Next();
        var again = Open(ControlRoomChannelTools.Kubectl, new("shop"), "c-5", grantId: "g-2");
        await _channels.Handle(_controlRoom, again, _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        await Next();
        await _channels.Handle(_controlRoom, again, _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        _replayed = await Next();

        _toolRunner.Available.Returns(false);
        await _channels.Handle(_controlRoom, Open(ControlRoomChannelTools.Kubectl, new("shop"), "c-6", grantId: "g-2"), _controlPlane, null, _outgoing.Writer, CancellationToken.None);
        _noTools = await Next();
    }

    [Fact] void should_say_it_opened() => _opened.Kind.ShouldEqual(TunnelFrameKind.Opened);
    [Fact] void should_send_what_the_tool_writes_as_data() => _frames[0].Kind.ShouldEqual(TunnelFrameKind.Data);
    [Fact] void should_say_which_stream_it_was() => _frames[0].Stream.ShouldEqual("stdout");
    [Fact] void should_pass_input_to_the_tool() => _session.Written.Single().ShouldEqual(new byte[] { 1, 2 });
    [Fact] void should_resize_the_terminal() => _session.Size.ShouldEqual((40, 120));
    [Fact] void should_close_the_channel_when_the_grant_is_revoked() => _closed.ErrorCode.ShouldEqual(ControlRoomErrors.ChannelClosed);
    [Fact] void should_end_the_session_of_the_tool() => _session.Disposed.ShouldBeTrue();
    [Fact] void should_refuse_a_write_channel_under_a_read_grant() => _writeRefused.ErrorCode.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_refuse_a_chronicle_write_under_the_read_capability() => _replayRefused.ErrorCode.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_refuse_a_tool_the_grant_does_not_give() => _noGrantForTool.ErrorCode.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_refuse_a_proof_that_was_already_used() => _replayed.ErrorCode.ShouldEqual(ControlRoomErrors.Replayed);
    [Fact] void should_say_so_when_the_operator_has_no_tool_pods() => _noTools.ErrorCode.ShouldEqual(ControlRoomErrors.UnknownOperation);
}
#endif
