// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Keeps the open tunnels, one per environment, and sends requests down them.
/// </summary>
/// <param name="authority">The <see cref="IControlRoomAuthority"/>, whose certificate signs the grants.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomSessions(IControlRoomAuthority authority, TimeProvider timeProvider) : IControlRoomSessions
{
    static readonly TimeSpan _grantLifetime = TimeSpan.FromMinutes(2);
    readonly ConcurrentDictionary<string, ControlRoomSession> _sessions = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public event Action<ControlRoomSessionInfo>? Connected;

    /// <inheritdoc/>
    public event Action<ControlRoomSessionInfo>? Disconnected;

    /// <inheritdoc/>
    public IReadOnlyList<ControlRoomSessionInfo> GetConnected() => [.. _sessions.Values.Select(_ => _.Info)];

    /// <inheritdoc/>
    public ControlRoomSessionInfo? Get(string environment) => _sessions.TryGetValue(environment, out var session) ? session.Info : null;

    /// <inheritdoc/>
    public async Task<ControlRoomAnswer> Send(string environment, ControlRoomRequest request, CancellationToken cancellationToken)
    {
        if (!_sessions.TryGetValue(environment, out var session))
        {
            return ControlRoomAnswer.NotConnected;
        }

        var requestId = Guid.NewGuid().ToString("N");
        var grant = ControlRoomGrants.Sign(
            new(request.Subject, requestId, request.Operation, request.Target, timeProvider.GetUtcNow() + _grantLifetime),
            authority.GetSigningCertificate());

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(request.Timeout);
        var answer = session.Expect(requestId, timeout.Token);
        await session.Outbound.Writer.WriteAsync(
            new()
            {
                Kind = TunnelFrameKind.Request,
                RequestId = requestId,
                Operation = request.Operation,
                Payload = request.Payload.ToArray(),
                Grant = grant
            },
            cancellationToken);

        try
        {
            return await answer;
        }
        catch (OperationCanceledException)
        {
            session.Forget(requestId);
            session.Outbound.Writer.TryWrite(new() { Kind = TunnelFrameKind.Cancel, RequestId = requestId });
            cancellationToken.ThrowIfCancellationRequested();
            return ControlRoomAnswer.TimedOut;
        }
    }

    /// <summary>
    /// Registers a tunnel that was just opened, closing the one the environment had before.
    /// </summary>
    /// <param name="environment">The id of the environment.</param>
    /// <param name="identity">The identity in its certificate.</param>
    /// <param name="hello">What it said about itself.</param>
    /// <returns>The session.</returns>
    internal ControlRoomSession Open(string environment, string identity, ControlRoomHello hello)
    {
        var now = timeProvider.GetUtcNow();
        var session = new ControlRoomSession(new(environment, identity, hello, now, now));
        if (_sessions.TryGetValue(environment, out var previous))
        {
            previous.Close();
        }

        _sessions[environment] = session;
        Connected?.Invoke(session.Info);
        return session;
    }

    /// <summary>
    /// Forgets a tunnel that closed.
    /// </summary>
    /// <param name="session">The session.</param>
    internal void Close(ControlRoomSession session)
    {
        session.Close();
        if (_sessions.TryGetValue(session.Info.Environment, out var current) && ReferenceEquals(current, session))
        {
            _sessions.TryRemove(session.Info.Environment, out _);
            Disconnected?.Invoke(session.Info);
        }
    }
}
