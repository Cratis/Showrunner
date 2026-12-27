// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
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
    const int MaximumHelloText = 128;
    static readonly TimeSpan _heartbeat = TimeSpan.FromSeconds(15);
    static readonly TimeSpan _helloWithin = TimeSpan.FromSeconds(10);
    static readonly TimeSpan _silenceMeansGone = TimeSpan.FromSeconds(60);
    static readonly TimeSpan _recheckEvery = TimeSpan.FromSeconds(60);

    /// <inheritdoc/>
    public async IAsyncEnumerable<TunnelFrame> Connect(IAsyncEnumerable<TunnelFrame> frames, CallContext context = default)
    {
        var http = context.ServerCallContext?.GetHttpContext() ?? throw new RpcException(new(StatusCode.Internal, "No HTTP context."));
        var (environment, identity, certificate) = await Authenticate(http, context.CancellationToken);

        // The stream is read under a token of its own, so that it can be ended when no hello comes in time and when the environment stops being allowed.
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
        await using var enumerator = frames.GetAsyncEnumerator(reading.Token);
        ControlRoomHello? said = null;
        try
        {
            var first = enumerator.MoveNextAsync().AsTask();
            if (await Task.WhenAny(first, Task.Delay(_helloWithin, timeProvider, context.CancellationToken)) == first)
            {
                if (await first && enumerator.Current.Kind == TunnelFrameKind.Hello)
                {
                    said = Bounded(ControlRoomJson.Read<ControlRoomHello>(enumerator.Current.Payload));
                }
            }
            else
            {
                // No hello in time: a stream that says nothing is not kept open.
                await reading.CancelAsync();
                await first.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or RpcException or IOException)
        {
            // The environment went away before it said hello.
        }

        if (said is null)
        {
            logger.NoHello(environment);
            throw new RpcException(new(StatusCode.InvalidArgument, "The first frame must be a hello."));
        }

        // Asked again right before the tunnel is registered: the environment may have been revoked while the stream waited to say hello.
        if (await authority.ResolveCertificate(certificate, context.CancellationToken) is null)
        {
            logger.IdentityRefused();
            throw new RpcException(new(StatusCode.PermissionDenied, "This identity may not open a tunnel."));
        }

        var session = sessions.Open(environment, identity, said);
        logger.Opened(environment, identity);
        var reader = Task.Run(() => Read(enumerator, session), CancellationToken.None);
        using var keepAlive = new CancellationTokenSource();
#pragma warning disable CA2025 // The certificate belongs to the connection, which outlives this call, and the task is awaited before the call ends.
        var pulse = Task.Run(() => Pulse(session, certificate, keepAlive.Token), CancellationToken.None);
#pragma warning restore CA2025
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
            await reading.CancelAsync();
            sessions.Close(session);
            logger.Closed(environment);
            await Task.WhenAll(reader, pulse).ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    static ControlRoomHello? Bounded(ControlRoomHello? hello) =>
        hello is null ? null : hello with { Version = Clamp(hello.Version) };

    static string Clamp(string? value)
    {
        value ??= string.Empty;
        return value.Length <= MaximumHelloText ? value : value[..MaximumHelloText];
    }

    async Task<(string Environment, string Identity, X509Certificate2 Certificate)> Authenticate(HttpContext http, CancellationToken cancellationToken)
    {
        var certificate = http.Connection.ClientCertificate ?? await http.Connection.GetClientCertificateAsync(cancellationToken);
        if (certificate is null || !ControlRoomChain.ChainsTo(certificate, authority.GetAuthority(), timeProvider.GetUtcNow(), ControlRoomChain.ClientAuthentication))
        {
            logger.NoValidCertificate();
            throw new RpcException(new(StatusCode.Unauthenticated, "A client certificate from the authority is required."));
        }

        var identity = ControlRoomChain.GetIdentity(certificate);
        var environment = identity is null ? null : await authority.ResolveCertificate(certificate, cancellationToken);
        if (identity is null || environment is null)
        {
            logger.IdentityRefused();
            throw new RpcException(new(StatusCode.PermissionDenied, "This identity may not open a tunnel."));
        }

        return (environment, identity, certificate);
    }

    async Task Read(IAsyncEnumerator<TunnelFrame> frames, ControlRoomSession session)
    {
        try
        {
            while (await frames.MoveNextAsync())
            {
                session.Seen(timeProvider.GetUtcNow());
                var frame = frames.Current;
                if (frame.Channel.Length > 0 && frame.Kind is TunnelFrameKind.Opened or TunnelFrameKind.Data or TunnelFrameKind.Response or TunnelFrameKind.Error)
                {
                    session.RouteChannel(frame);
                }
                else if (frame.Kind is TunnelFrameKind.Response or TunnelFrameKind.Error)
                {
                    session.Answer(frame);
                }
                else if (frame.Kind == TunnelFrameKind.GrantState)
                {
                    sessions.ReportGrants(session.Info.Environment, frame);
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

    async Task Pulse(ControlRoomSession session, X509Certificate2 certificate, CancellationToken cancellationToken)
    {
        try
        {
            var expires = new DateTimeOffset(certificate.NotAfter.ToUniversalTime());
            var checkedAt = timeProvider.GetUtcNow();
            using var timer = new PeriodicTimer(_heartbeat, timeProvider);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var now = timeProvider.GetUtcNow();
                if (now - session.Info.LastSeen > _silenceMeansGone || now >= expires || !await StillAllowed())
                {
                    session.Outbound.Writer.TryComplete();
                    return;
                }

                // A tunnel does not outlive what it was opened with: the certificate expiring ends it, and so does the environment being revoked,
                // which is asked again here because the revocation only closes the tunnels that were registered when it happened.
                async Task<bool> StillAllowed()
                {
                    if (now - checkedAt < _recheckEvery)
                    {
                        return true;
                    }

                    checkedAt = now;
                    try
                    {
                        return await authority.ResolveCertificate(certificate, cancellationToken) is not null;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // Not being able to ask is not an answer: the tunnel is kept and asked about again.
                        return true;
                    }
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
