// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Runs the interactive channels of a tunnel: a session of kubectl, the Chronicle CLI, mongosh, an exec or a followed log, in a tool pod, with bytes
/// flowing both ways. Opening one is checked like any request, against its grant, and revoking the grant closes it.
/// </summary>
/// <param name="store">The <see cref="ControlRoomGrantStore"/>.</param>
/// <param name="registry">The <see cref="ControlRoomGrantRegistry"/>.</param>
/// <param name="runner">The <see cref="IControlRoomToolRunner"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomChannels(ControlRoomGrantStore store, ControlRoomGrantRegistry registry, IControlRoomToolRunner runner, TimeProvider timeProvider, ILogger<ControlRoomChannels> logger)
{
    readonly ConcurrentDictionary<string, RunningChannel> _open = new(StringComparer.Ordinal);

    /// <summary>
    /// Handles a frame that belongs to a channel: its opening, bytes for it, a resize, or the end of it.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="controlPlane">The certificate of the control plane.</param>
    /// <param name="identity">The identity of this environment.</param>
    /// <param name="outgoing">Where the frames that leave on the tunnel are written.</param>
    /// <param name="cancellationToken">Cancelled when the tunnel closes, which closes every channel on it.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Handle(ControlRoom controlRoom, TunnelFrame frame, X509Certificate2 controlPlane, string? identity, ChannelWriter<TunnelFrame> outgoing, CancellationToken cancellationToken)
    {
        var key = ControlRoomGrantStore.KeyOf(controlRoom) + "/" + frame.RequestId;
        switch (frame.Kind)
        {
            case TunnelFrameKind.Open:
                var refusal = await Open(controlRoom, frame, key, controlPlane, identity, outgoing, cancellationToken);
                if (refusal.Length > 0)
                {
                    await outgoing.WriteAsync(new() { Kind = TunnelFrameKind.Error, RequestId = frame.RequestId, Channel = frame.RequestId, Operation = frame.Operation, ErrorCode = refusal, Final = true }, CancellationToken.None);
                }

                break;

            case TunnelFrameKind.Data when _open.TryGetValue(key, out var target) && (frame.Stream.Length == 0 || string.Equals(frame.Stream, "stdin", StringComparison.Ordinal)):
                await target.Session.Write(frame.Payload, cancellationToken);
                break;

            case TunnelFrameKind.Resize when _open.TryGetValue(key, out var resized):
                var size = ControlRoomJson.Read<ChannelSize>(frame.Payload);
                if (size is not null)
                {
                    await resized.Session.Resize(size.Rows, size.Columns, cancellationToken);
                }

                break;

            case TunnelFrameKind.Cancel when _open.TryGetValue(key, out var closing):
                await closing.Cancellation.CancelAsync();
                break;
        }
    }

    async Task<string> Open(ControlRoom controlRoom, TunnelFrame frame, string key, X509Certificate2 controlPlane, string? identity, ChannelWriter<TunnelFrame> outgoing, CancellationToken tunnel)
    {
        var tool = frame.Operation;
        var open = ControlRoomJson.Read<ControlRoomOpenChannel>(frame.Payload);
        var capabilityName = ControlRoomChannelTools.Capability(tool, open?.Write ?? false);
        if (open is null || capabilityName is null || frame.RequestId.Length == 0)
        {
            return ControlRoomErrors.InvalidRequest;
        }

        var now = timeProvider.GetUtcNow();
        var proof = ControlRoomGrants.Verify(frame.Grant, controlPlane, frame.RequestId, tool, open.Target, now, identity, frame.Payload);
        if (proof is null || string.IsNullOrEmpty(proof.GrantId))
        {
            return ControlRoomErrors.NoGrant;
        }

        var resource = await store.Get(controlRoom, proof.GrantId, tunnel);
        var grantKey = ControlRoomGrantRegistry.KeyOf(controlRoom.Metadata.NamespaceProperty, proof.GrantId);
        if (resource is not null && registry.WasRevoked(grantKey))
        {
            return ControlRoomErrors.GrantRevoked;
        }

        var record = resource is null ? null : ControlRoomGrantMapping.ToRecord(resource);
        var decision = ControlRoomGrantAdmission.Check(record, proof, capabilityName, open.Target, now);
        if (!decision.Allowed)
        {
            return decision.ErrorCode;
        }

        if (!ControlRoomPolicy.Offers(controlRoom.Spec, capabilityName))
        {
            return ControlRoomErrors.NotAllowed;
        }

        if (!runner.Available)
        {
            return ControlRoomErrors.UnknownOperation;
        }

        // The Chronicle CLI serves reading and writing from one tool, so which one a command is, is decided by its verb.
        if (tool == ControlRoomChannelTools.Chronicle)
        {
            if (open.Command is not { Count: > 0 })
            {
                return ControlRoomErrors.InvalidRequest;
            }

            var verb = ControlRoomChronicleVerbs.Authorize(open.Command, record!.Definition.Capabilities);
            if (verb.Length > 0)
            {
                return verb;
            }
        }

        if (!await store.RememberProof(resource!, frame.RequestId, proof.ExpiresAt, tunnel))
        {
            return ControlRoomErrors.Replayed;
        }

#pragma warning disable CA2000 // The channel owns both and releases them when it ends, in Pump.
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(tunnel);
        var registration = registry.Register(grantKey, open.Write, cancellation);
#pragma warning restore CA2000
        if (registry.WasRevoked(grantKey))
        {
            registration.Dispose();
            cancellation.Dispose();
            return ControlRoomErrors.GrantRevoked;
        }

        IControlRoomToolSession session;
        try
        {
            session = await runner.Start(controlRoom, resource!, tool, open, cancellation.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            registration.Dispose();
            cancellation.Dispose();
            logger.OperationFailed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, "channel." + tool, exception);
            return ControlRoomErrors.Failed;
        }

        var channel = new RunningChannel(session, cancellation);
        _open[key] = channel;
        await outgoing.WriteAsync(new() { Kind = TunnelFrameKind.Opened, RequestId = frame.RequestId, Channel = frame.RequestId, Operation = tool }, CancellationToken.None);
        _ = Task.Run(() => Pump(key, frame, channel, registration, outgoing), CancellationToken.None);
        return string.Empty;
    }

    async Task Pump(string key, TunnelFrame opened, RunningChannel channel, IDisposable registration, ChannelWriter<TunnelFrame> outgoing)
    {
        var code = string.Empty;
        try
        {
            await foreach (var (stream, data) in channel.Session.Output(channel.Cancellation.Token))
            {
                await outgoing.WriteAsync(new() { Kind = TunnelFrameKind.Data, RequestId = opened.RequestId, Channel = opened.RequestId, Stream = stream, Payload = data }, CancellationToken.None);
            }
        }
        catch (OperationCanceledException)
        {
            // The grant was revoked or ended, the control plane closed the channel, or the tunnel went away. The channel is closed in every case.
            code = ControlRoomErrors.ChannelClosed;
        }
        catch (Exception)
        {
            code = ControlRoomErrors.Failed;
        }
        finally
        {
            _open.TryRemove(key, out _);
            registration.Dispose();
            await channel.Session.DisposeAsync();
            channel.Cancellation.Dispose();
        }

        // A channel that was cancelled is closed with a reason, so the holder is told why it ended.
        outgoing.TryWrite(code.Length > 0
            ? new() { Kind = TunnelFrameKind.Error, RequestId = opened.RequestId, Channel = opened.RequestId, Operation = opened.Operation, ErrorCode = code, Final = true }
            : new() { Kind = TunnelFrameKind.Response, RequestId = opened.RequestId, Channel = opened.RequestId, Operation = opened.Operation, Final = true });
    }

    sealed record RunningChannel(IControlRoomToolSession Session, CancellationTokenSource Cancellation);

    sealed record ChannelSize(int Rows, int Columns);
}
