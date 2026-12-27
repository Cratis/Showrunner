// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using Cratis.Showrunner.ControlRoom;
using Grpc.Net.Client;
using Microsoft.Extensions.Hosting;
using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Keeps the tunnel of every control room open. The operator connects out; nothing is opened in the environment. A control room that has no
/// certificate yet is waited for, and a tunnel that closes is opened again with a growing pause.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="enrollments">The <see cref="ControlRoomEnrollments"/>.</param>
/// <param name="dispatcher">The <see cref="ControlRoomDispatcher"/>.</param>
/// <param name="reporter">The <see cref="ControlRoomGrantReporter"/>.</param>
/// <param name="store">The <see cref="ControlRoomGrantStore"/>.</param>
/// <param name="channels">The <see cref="ControlRoomChannels"/>.</param>
/// <param name="options">The <see cref="ControlRoomOptions"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomTunnels(
    IControlRoomCluster cluster,
    ControlRoomEnrollments enrollments,
    ControlRoomDispatcher dispatcher,
    ControlRoomGrantReporter reporter,
    ControlRoomGrantStore store,
    ControlRoomChannels channels,
    ControlRoomOptions options,
    TimeProvider timeProvider,
    ILogger<ControlRoomTunnels> logger) : BackgroundService
{
    static readonly TimeSpan _look = TimeSpan.FromSeconds(15);
    static readonly TimeSpan _heartbeat = TimeSpan.FromSeconds(15);
    static readonly TimeSpan _silenceMeansGone = TimeSpan.FromSeconds(60);
    static readonly TimeSpan _longestPause = TimeSpan.FromSeconds(60);
    static readonly TimeSpan _goodbyeGrace = TimeSpan.FromSeconds(2);
    static readonly string _version = typeof(ControlRoomTunnels).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    readonly ConcurrentDictionary<string, Runner> _runners = new(StringComparer.Ordinal);
    readonly ConcurrentDictionary<string, bool> _connected = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets whether the tunnel of a control room is open.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    /// <returns>True when it is open.</returns>
    public bool IsConnected(ControlRoom controlRoom) => _connected.TryGetValue(Key(controlRoom), out var open) && open;

    /// <summary>
    /// Stops keeping the tunnel of a control room that was deleted.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    public void Forget(ControlRoom controlRoom)
    {
        var key = Key(controlRoom);
        if (_runners.TryRemove(key, out var runner))
        {
            runner.Stop();
        }

        _connected.TryRemove(key, out _);
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(_look, timeProvider);
        do
        {
            try
            {
                await Keep(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.ListingFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    static string Key(ControlRoom controlRoom) => controlRoom.Metadata.NamespaceProperty + "/" + controlRoom.Metadata.Name;

    static string Describe(ControlRoomSpec spec) => string.Join('|', spec.Endpoint, spec.CertificateSecretName, string.Join(',', spec.AllowedOperations), string.Join(',', spec.Namespaces));

    static SocketsHttpHandler CreateHandler(X509Certificate2 client, X509Certificate2 authority, TimeProvider timeProvider, Action<X509Certificate2> controlPlane)
    {
        var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(20),
            KeepAlivePingDelay = TimeSpan.FromSeconds(30),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(20),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
            AllowAutoRedirect = false
        };
#pragma warning disable CA5398 // The tunnel accepts TLS 1.3 only, like the authority.
        handler.SslOptions.EnabledSslProtocols = System.Security.Authentication.SslProtocols.Tls13;
#pragma warning restore CA5398
        handler.SslOptions.ClientCertificates = [client];
        handler.SslOptions.RemoteCertificateValidationCallback = (_, certificate, _, errors) =>
        {
            // Only the authority the enrollment named is trusted, and the name must match the address that was dialed.
            if (certificate is X509Certificate2 server
                && !errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch)
                && !errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable)
                && ControlRoomChain.ChainsTo(server, authority, timeProvider.GetUtcNow(), ControlRoomChain.ServerAuthentication))
            {
                controlPlane(X509CertificateLoader.LoadCertificate(server.RawData));
                return true;
            }

            return false;
        };
        return handler;
    }

    async Task Keep(CancellationToken stoppingToken)
    {
        var present = new HashSet<string>(StringComparer.Ordinal);
        foreach (var controlRoom in await cluster.ListControlRooms(stoppingToken))
        {
            // A control room the controller reports as invalid gets no tunnel: it is treated as if it were not there.
            if (ControlRoomSpecValidator.Problem(controlRoom, options) is not null)
            {
                continue;
            }

            var key = Key(controlRoom);
            present.Add(key);
            if (_runners.TryGetValue(key, out var runner) && runner.Spec == Describe(controlRoom.Spec))
            {
                runner.Update(controlRoom);
                continue;
            }

            runner?.Stop();
#pragma warning disable CA2000 // The runner owns it and cancels it when it is replaced or gone; the host stopping cancels it through the link.
            var started = new Runner(controlRoom, Describe(controlRoom.Spec), CancellationTokenSource.CreateLinkedTokenSource(stoppingToken));
#pragma warning restore CA2000
            _runners[key] = started;
            _ = Task.Run(() => Run(key, started, started.Cancellation.Token), CancellationToken.None);
        }

        foreach (var gone in _runners.Keys.Where(_ => !present.Contains(_)).ToArray())
        {
            if (_runners.TryRemove(gone, out var runner))
            {
                runner.Stop();
            }

            _connected.TryRemove(gone, out _);
        }
    }

    async Task Run(string key, Runner runner, CancellationToken cancellationToken)
    {
        var pause = TimeSpan.FromSeconds(1);
        while (!cancellationToken.IsCancellationRequested)
        {
            var started = timeProvider.GetUtcNow();
            try
            {
                var held = await enrollments.Read(runner.ControlRoom, cancellationToken);
                if (held is null)
                {
                    await Task.Delay(_look, timeProvider, cancellationToken);
                    continue;
                }

                await Open(key, runner, held.Value.Credentials, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.TunnelClosed(runner.ControlRoom.Metadata.NamespaceProperty, runner.ControlRoom.Metadata.Name, exception.GetType().Name);
            }
            finally
            {
                _connected[key] = false;
            }

            pause = timeProvider.GetUtcNow() - started > TimeSpan.FromSeconds(30) ? TimeSpan.FromSeconds(1) : TimeSpan.FromTicks(Math.Min(pause.Ticks * 2, _longestPause.Ticks));
            try
            {
                await Task.Delay(pause, timeProvider, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    async Task Open(string key, Runner runner, ControlRoomCredentials credentials, CancellationToken cancellationToken)
    {
        using var client = credentials.LoadCertificate();
        using var authority = credentials.LoadAuthority();
        X509Certificate2? controlPlane = null;
        using var handler = CreateHandler(client, authority, timeProvider, certificate => controlPlane = certificate);
        using var channel = GrpcChannel.ForAddress(string.IsNullOrWhiteSpace(runner.ControlRoom.Spec.Endpoint) ? credentials.Endpoint : runner.ControlRoom.Spec.Endpoint, new GrpcChannelOptions { HttpHandler = handler, DisposeHttpClient = false });
        var tunnel = channel.CreateGrpcService<IControlRoomTunnel>();

        var outgoing = Channel.CreateUnbounded<TunnelFrame>(new() { SingleReader = true });
        var controlRoom = runner.ControlRoom;
        await outgoing.Writer.WriteAsync(
            new()
            {
                Kind = TunnelFrameKind.Hello,
                Payload = ControlRoomJson.Write(new ControlRoomHello(_version, controlRoom.Metadata.NamespaceProperty, [.. controlRoom.Spec.AllowedOperations], ControlRoomContract.Revision))
            },
            cancellationToken);

        // The control plane mirrors the grants of this environment, so it is told every one of them when the tunnel opens: it never holds a grant the environment has dropped.
        var controlRoomKey = ControlRoomGrantStore.KeyOf(controlRoom);
        reporter.Attach(controlRoomKey, outgoing.Writer);
        var held = await store.List(controlRoom, cancellationToken);
        reporter.ReportAll(controlRoomKey, new([.. held.Select(_ => ControlRoomGrantMapping.ToState(ControlRoomGrantMapping.ToRecord(_), "environment"))]));

        // When the operator stops or the control room changes, it says goodbye and gives the frame a moment to leave before it closes, so the control plane
        // knows the gap is on purpose and how long to expect it to last.
        using var session = new CancellationTokenSource();
        await using var goodbye = cancellationToken.Register(() =>
        {
            outgoing.Writer.TryWrite(new() { Kind = TunnelFrameKind.Goodbye, Payload = ControlRoomJson.Write(new ControlRoomGoodbye("restarting", 120)) });
            session.CancelAfter(_goodbyeGrace);
        });
        var running = new ConcurrentDictionary<string, CancellationTokenSource>(StringComparer.Ordinal);
        var lastHeard = timeProvider.GetUtcNow();
        var pulse = Task.Run(() => Pulse(outgoing.Writer, () => timeProvider.GetUtcNow() - lastHeard > _silenceMeansGone, session), CancellationToken.None);
        try
        {
            await foreach (var frame in tunnel.Connect(outgoing.Reader.ReadAllAsync(session.Token), new CallContext(new global::Grpc.Core.CallOptions(cancellationToken: session.Token))).WithCancellation(session.Token))
            {
                lastHeard = timeProvider.GetUtcNow();
                if (!_connected.GetValueOrDefault(key))
                {
                    _connected[key] = true;
                    logger.TunnelOpened(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name);
                }

                switch (frame.Kind)
                {
                    case TunnelFrameKind.Request when controlPlane is not null:
                        var current = runner.ControlRoom;
                        var plane = controlPlane;
                        var cancel = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
                        running[frame.RequestId] = cancel;
                        _ = Task.Run(
                            async () =>
                            {
                                try
                                {
                                    var answer = await dispatcher.Handle(current, frame, plane, _version, credentials.Identity, cancel.Token);
                                    await outgoing.Writer.WriteAsync(answer, CancellationToken.None);
                                }
                                catch (OperationCanceledException)
                                {
                                    await outgoing.Writer.WriteAsync(new() { Kind = TunnelFrameKind.Error, RequestId = frame.RequestId, ErrorCode = ControlRoomErrors.Cancelled, Final = true }, CancellationToken.None);
                                }
                                finally
                                {
                                    running.TryRemove(frame.RequestId, out _);
                                    cancel.Dispose();
                                }
                            },
                            CancellationToken.None);
                        break;

                    case TunnelFrameKind.Open or TunnelFrameKind.Data or TunnelFrameKind.Resize when controlPlane is not null:
                        await channels.Handle(runner.ControlRoom, frame, controlPlane, credentials.Identity, outgoing.Writer, session.Token);
                        break;

                    case TunnelFrameKind.Cancel:
                        if (running.TryGetValue(frame.RequestId, out var toCancel))
                        {
                            await toCancel.CancelAsync();
                        }
                        else if (controlPlane is not null)
                        {
                            await channels.Handle(runner.ControlRoom, frame, controlPlane, credentials.Identity, outgoing.Writer, session.Token);
                        }

                        break;
                }
            }
        }
        finally
        {
            await session.CancelAsync();
            reporter.Detach(controlRoomKey, outgoing.Writer);
            outgoing.Writer.TryComplete();
            controlPlane?.Dispose();
            await pulse.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    async Task Pulse(ChannelWriter<TunnelFrame> writer, Func<bool> silent, CancellationTokenSource session)
    {
        try
        {
            using var timer = new PeriodicTimer(_heartbeat, timeProvider);
            while (await timer.WaitForNextTickAsync(session.Token))
            {
                if (silent())
                {
                    await session.CancelAsync();
                    return;
                }

                writer.TryWrite(new() { Kind = TunnelFrameKind.Heartbeat });
            }
        }
        catch (OperationCanceledException)
        {
            // The tunnel closed.
        }
    }

    sealed class Runner(ControlRoom controlRoom, string spec, CancellationTokenSource cancellation)
    {
        public ControlRoom ControlRoom { get; private set; } = controlRoom;

        public string Spec { get; } = spec;

        public CancellationTokenSource Cancellation { get; } = cancellation;

        public void Update(ControlRoom latest) => ControlRoom = latest;

        public void Stop() => Cancellation.Cancel();
    }
}
