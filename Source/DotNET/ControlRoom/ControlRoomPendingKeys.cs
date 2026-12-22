// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Keeps the keys of issuances an authority has not answered yet, in memory only, so that asking again uses the same key. A key is forgotten once the
/// authority has answered, on the first use after <see cref="Lifetime"/>, or when <see cref="Capacity"/> newer ones are waiting, and is then overwritten.
/// The oldest makes room rather than the newest being refused, so attempts nobody finishes cannot stop new ones.
/// </summary>
sealed class ControlRoomPendingKeys
{
    /// <summary>
    /// The most keys kept.
    /// </summary>
    internal const int Capacity = 256;

    /// <summary>
    /// How long a key is kept. It is how long Chronicle's own federation peers keep theirs (v19.263.1).
    /// </summary>
    internal static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    readonly Dictionary<string, Pending> _pending = new(StringComparer.Ordinal);
    readonly Lock _lock = new();

    /// <summary>
    /// Gets the key of an attempt, making one when none is waiting.
    /// </summary>
    /// <param name="attempt">What identifies the attempt.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The key, which the caller disposes, and what to pass to <see cref="Forget"/>.</returns>
    public (ECDsa Key, object Handle) Get(string attempt, DateTimeOffset now)
    {
        lock (_lock)
        {
            foreach (var expired in _pending.Where(_ => now - _.Value.Created >= Lifetime).ToArray())
            {
                Remove(expired.Key, expired.Value);
            }

            if (_pending.TryGetValue(attempt, out var pending))
            {
                var kept = ECDsa.Create();
                kept.ImportPkcs8PrivateKey(pending.Pkcs8, out _);
                return (kept, pending);
            }

            if (_pending.Count >= Capacity)
            {
                var oldest = _pending.MinBy(_ => _.Value.Created);
                Remove(oldest.Key, oldest.Value);
            }

            var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            pending = new(key.ExportPkcs8PrivateKey(), now);
            _pending[attempt] = pending;
            return (key, pending);
        }
    }

    /// <summary>
    /// Forgets the key a call used. A newer key of the same attempt is kept.
    /// </summary>
    /// <param name="attempt">What identifies the attempt.</param>
    /// <param name="handle">The handle <see cref="Get"/> returned.</param>
    public void Forget(string attempt, object handle)
    {
        lock (_lock)
        {
            if (_pending.TryGetValue(attempt, out var pending) && ReferenceEquals(pending, handle))
            {
                Remove(attempt, pending);
            }
        }
    }

    void Remove(string attempt, Pending pending)
    {
        _pending.Remove(attempt);
        CryptographicOperations.ZeroMemory(pending.Pkcs8);
    }

    sealed class Pending(byte[] pkcs8, DateTimeOffset created)
    {
        public byte[] Pkcs8 { get; } = pkcs8;

        public DateTimeOffset Created { get; } = created;
    }
}
