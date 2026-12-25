// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Grpc.Core;
using Microsoft.AspNetCore.Http;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// The endpoint an environment opens its tunnel to. It knows the environment by the certificate it presents, which must chain to the authority, and
/// by what the authority's side says about the identity in it; nothing the environment sends decides who it is.
/// </summary>
/// <param name="authority">The <see cref="IControlRoomAuthority"/>.</param>
/// <param name="sessions">The <see cref="ControlRoomSessions"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomTunnelService(
    IControlRoomAuthority authority,
    ControlRoomSessions sessions,
    TimeProvider timeProvider,
    ILogger<ControlRoomTunnelService> logger) : IControlRoomTunnel
{
    static readonly TimeSpan _heartbeat = TimeSpan.FromSeconds(15);
    static readonly TimeSpan _helloWithin = TimeSpan.FromSeconds(10);
    static readonly TimeSpan _silenceMeansGone = TimeSpan.FromSeconds(60);

    /// <inheritdoc/>
    public async IAsyncEnumerable<TunnelFrame> Connect(IAsyncEnumerable<TunnelFrame> frames, CallContext context = default)
    {
        var http = context.ServerCallContext?.GetHttpContext() ?? throw new RpcException(new(StatusCode.Internal, "No HTTP context."));
        var (environment, identity) = await Authenticate(http, context.CancellationToken);

        await using var enumerator = frames.GetAsyncEnumerator(context.CancellationToken);
        using var hello = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
        hello.CancelAfter(_helloWithin);
        ControlRoomHello? said = null;
        try
        {
            if (await enumerator.MoveNextAsync() && enumerator.Current.Kind == TunnelFrameKind.Hello)
            {
                said = ControlRoomJson.Read<ControlRoomHello>(enumerator.Current.Payload);
            }
        }
        catch (OperationCanceledException) when (hello.IsCancellationRequested && !context.CancellationToken.IsCancellationRequested)
        {
            // No hello in time.
        }

        if (said is null)
        {
            logger.NoHello(environment);
            throw new RpcException(new(StatusCode.InvalidArgument, "The first frame must be a hello."));
        }

        var session = sessions.Open(environment, identity, said);
        logger.Opened(environment, identity);
        var reader = Task.Run(() => Read(enumerator, session), CancellationToken.None);
        using var keepAlive = new CancellationTokenSource();
        var pulse = Task.Run(() => Pulse(session, keepAlive.Token), CancellationToken.None);
        try
        {
            await foreach (var frame in session.Outbound.Reader.ReadAllAsync(context.CancellationToken))
            {
                yield return frame;
            }
        }
        finally
        {
            await keepAlive.CancelAsync();
            sessions.Close(session);
            logger.Closed(environment);
            await Task.WhenAll(reader, pulse).ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    async Task<(string Environment, string Identity)> Authenticate(HttpContext http, CancellationToken cancellationToken)
    {
        var certificate = http.Connection.ClientCertificate ?? await http.Connection.GetClientCertificateAsync(cancellationToken);
        if (certificate is null || !ControlRoomChain.ChainsTo(certificate, authority.GetAuthority(), timeProvider.GetUtcNow(), ControlRoomChain.ClientAuthentication))
        {
            logger.NoValidCertificate();
            throw new RpcException(new(StatusCode.Unauthenticated, "A client certificate from the authority is required."));
        }

        var identity = ControlRoomChain.GetIdentity(certificate);
        var environment = identity is null ? null : await authority.Resolve(identity, cancellationToken);
        if (identity is null || environment is null)
        {
            logger.IdentityRefused();
            throw new RpcException(new(StatusCode.PermissionDenied, "This identity may not open a tunnel."));
        }

        return (environment, identity);
    }

    async Task Read(IAsyncEnumerator<TunnelFrame> frames, ControlRoomSession session)
    {
        try
        {
            while (await frames.MoveNextAsync())
            {
                session.Seen(timeProvider.GetUtcNow());
                var frame = frames.Current;
                if (frame.Kind is TunnelFrameKind.Response or TunnelFrameKind.Error)
                {
                    session.Answer(frame);
                }
                else if (frame.Kind == TunnelFrameKind.Heartbeat && frame.Payload.Length > 0 && ControlRoomJson.Read<ControlRoomDigest>(frame.Payload) is { } digest)
                {
                    session.Summarized(digest);
                }
                else if (frame.Kind == TunnelFrameKind.Goodbye && ControlRoomJson.Read<ControlRoomGoodbye>(frame.Payload) is { } goodbye)
                {
                    session.SaidGoodbye(goodbye, timeProvider.GetUtcNow());
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or RpcException or IOException)
        {
            // The environment went away.
        }
        finally
        {
            session.Outbound.Writer.TryComplete();
        }
    }

    async Task Pulse(ControlRoomSession session, CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(_heartbeat, timeProvider);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (timeProvider.GetUtcNow() - session.Info.LastSeen > _silenceMeansGone)
                {
                    session.Outbound.Writer.TryComplete();
                    return;
                }

                session.Outbound.Writer.TryWrite(new() { Kind = TunnelFrameKind.Heartbeat });
            }
        }
        catch (OperationCanceledException)
        {
            // The tunnel closed.
        }
    }
}
