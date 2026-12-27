// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Keys;

/// <summary>
/// Reserved paths in Chronicle's Vault mount.
/// </summary>
internal static class VaultKeyPaths
{
    /// <summary>
    /// The root directory of Chronicle's current key layout.
    /// </summary>
    public const string CurrentRoot = "k1";

    /// <summary>
    /// Checks whether a secret is a layout or migration marker, rather than recoverable key material.
    /// </summary>
    /// <param name="path">The secret's path relative to the mount.</param>
    /// <returns>Whether the path is reserved for a marker.</returns>
    public static bool IsMarker(string path) =>
        string.Equals(path, "~layout", StringComparison.Ordinal) ||
        string.Equals(path, CurrentRoot + "/~migration-lock", StringComparison.Ordinal);
}
