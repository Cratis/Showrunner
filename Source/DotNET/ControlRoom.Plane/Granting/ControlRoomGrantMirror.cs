// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Microsoft.Extensions.Hosting;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Keeps the plane's view of grants true to what the environment holds. The environment owns its grants and tells the plane when one changes, so a grant its
/// owner deleted with kubectl is recorded here as revoked by the environment, and a grant the environment no longer holds after a reconnect is too. The plane
/// never decides that a grant is gone on its own: only the environment's word, or its own revocation, ends one.
/// </summary>
/// <param name="sessions">The <see cref="IControlRoomSessions"/>.</param>
/// <param name="grants">The <see cref="IControlRoomGrantLedger"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomGrantMirror(IControlRoomSessions sessions, IControlRoomGrantLedger grants, ILogger<ControlRoomGrantMirror> logger) : IHostedService
{
    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        sessions.GrantStateReported += OnState;
        sessions.GrantsReported += OnSet;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        sessions.GrantStateReported -= OnState;
        sessions.GrantsReported -= OnSet;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Takes the environment's word about one grant.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="state">What it says.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Take(string environment, ControlRoomGrantState state)
    {
        if (state.State == ControlRoomGrantKinds.Active && !state.WriteRevoked)
        {
            return;
        }

        var current = await grants.Find(state.GrantId);
        if (current is null || current.Environment != environment || current.State != ControlRoomGrantKinds.Active)
        {
            return;
        }

        if (state.State == ControlRoomGrantKinds.Active)
        {
            if (!current.WriteRevoked)
            {
                await grants.Append(state.GrantId, new ControlRoomGrantRevoked("write", state.By, "Reported by the environment."));
            }

            return;
        }

        await grants.Append(state.GrantId, new ControlRoomGrantRevoked("all", state.By, "Reported by the environment."));
    }

    /// <summary>
    /// Takes the environment's word about all its grants: a grant the plane holds as active for it that is not in the set is gone.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="set">The grants it holds.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Take(string environment, ControlRoomGrantSet set)
    {
        var held = set.Grants.ToDictionary(_ => _.GrantId, StringComparer.Ordinal);
        foreach (var grant in await grants.ActiveFor(environment))
        {
            if (!held.TryGetValue(grant.Id, out var state))
            {
                await grants.Append(grant.Id, new ControlRoomGrantRevoked("all", "environment", "The environment no longer holds the grant."));
            }
            else
            {
                await Take(environment, state);
            }
        }
    }

    void OnState(string environment, ControlRoomGrantState state) => Run(() => Take(environment, state));

    void OnSet(string environment, ControlRoomGrantSet set) => Run(() => Take(environment, set));

    void Run(Func<Task> take) =>
        _ = Task.Run(
            async () =>
            {
                try
                {
                    await take();
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.FailedToMirror(exception);
                }
            },
            CancellationToken.None);
}

/// <summary>
/// Log messages of <see cref="ControlRoomGrantMirror"/>.
/// </summary>
internal static partial class ControlRoomGrantMirrorLogMessages
{
    [LoggerMessage(LogLevel.Error, "The plane could not record what an environment said about its grants")]
    internal static partial void FailedToMirror(this ILogger<ControlRoomGrantMirror> logger, Exception exception);
}
