// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// The secret part of an enrollment code: made once, shown once, and kept only as a hash.
/// </summary>
public static class ControlRoomSecrets
{
    /// <summary>
    /// Makes a new secret.
    /// </summary>
    /// <returns>A random secret.</returns>
    public static string New() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>
    /// Hashes a secret for keeping.
    /// </summary>
    /// <param name="secret">The secret.</param>
    /// <returns>The hash.</returns>
    public static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>
    /// Whether a secret is the one a hash was made from, compared in constant time.
    /// </summary>
    /// <param name="secret">The secret offered.</param>
    /// <param name="hash">The kept hash.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public static bool Matches(string secret, string hash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(secret)), Encoding.ASCII.GetBytes(hash));
}
