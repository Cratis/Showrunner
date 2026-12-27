// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Knows what is running under each grant, so that revoking a grant can stop it at once: the requests in flight and the channels that are open.
/// It also remembers which grants were revoked, so that a request that arrives after the resource is gone is told it was revoked and not that it is unknown.
/// </summary>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomGrantRegistry(TimeProvider timeProvider)
{
    const int MaximumRevoked = 1000;
    readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Running>> _running = new(StringComparer.Ordinal);
    readonly ConcurrentDictionary<string, DateTimeOffset> _revoked = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the key a grant is known by.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="id">The id of the grant.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(string @namespace, string id) => @namespace + "/" + id;

    /// <summary>
    /// Registers something that runs under a grant.
    /// </summary>
    /// <param name="key">The namespace and the id of the grant.</param>
    /// <param name="write">Whether it needs a write capability.</param>
    /// <param name="cancellation">What to cancel to stop it.</param>
    /// <returns>A handle that, when disposed, forgets it.</returns>
    public IDisposable Register(string key, bool write, CancellationTokenSource cancellation)
    {
        var id = Guid.NewGuid();
        var set = _running.GetOrAdd(key, _ => new());
        set[id] = new(write, cancellation);
        return new Registration(() => set.TryRemove(id, out _));
    }

    /// <summary>
    /// Gets how many requests and channels run under a grant.
    /// </summary>
    /// <param name="key">The namespace and the id of the grant.</param>
    /// <returns>The count.</returns>
    public int CountRunning(string key) => _running.TryGetValue(key, out var set) ? set.Count : 0;

    /// <summary>
    /// Stops what runs under a grant.
    /// </summary>
    /// <param name="key">The namespace and the id of the grant.</param>
    /// <param name="writeOnly">Whether to stop only what writes.</param>
    /// <returns>How many were stopped.</returns>
    public int Cancel(string key, bool writeOnly)
    {
        if (!_running.TryGetValue(key, out var set))
        {
            return 0;
        }

        var stopped = 0;
        foreach (var running in set.Values.Where(_ => !writeOnly || _.Write).ToArray())
        {
            try
            {
                running.Cancellation.Cancel();
                stopped++;
            }
            catch (ObjectDisposedException)
            {
                // It finished while it was being stopped, which is what was wanted.
            }
        }

        return stopped;
    }

    /// <summary>
    /// Remembers that a grant was revoked.
    /// </summary>
    /// <param name="key">The namespace and the id of the grant.</param>
    public void Revoked(string key)
    {
        if (_revoked.Count >= MaximumRevoked)
        {
            foreach (var oldest in _revoked.OrderBy(_ => _.Value).Take(MaximumRevoked / 10).Select(_ => _.Key).ToArray())
            {
                _revoked.TryRemove(oldest, out _);
            }
        }

        _revoked[key] = timeProvider.GetUtcNow();
    }

    /// <summary>
    /// Gets whether a grant was revoked while this operator has been running.
    /// </summary>
    /// <param name="key">The namespace and the id of the grant.</param>
    /// <returns><see langword="true"/> when it was.</returns>
    public bool WasRevoked(string key) => _revoked.ContainsKey(key);

    sealed record Running(bool Write, CancellationTokenSource Cancellation);

    sealed class Registration(Action release) : IDisposable
    {
        public void Dispose() => release();
    }
}
