// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// Wraps the private key of the root with a key kept outside the database, so whoever can read the database alone cannot sign a certificate.
/// </summary>
public interface IRootKeyProtection
{
    /// <summary>
    /// Wraps a secret.
    /// </summary>
    /// <param name="plain">The secret.</param>
    /// <param name="purpose">What the secret is for, bound into the wrapping so it cannot be moved to another use.</param>
    /// <returns>The wrapped secret.</returns>
    byte[] Protect(byte[] plain, string purpose);

    /// <summary>
    /// Unwraps a secret.
    /// </summary>
    /// <param name="wrapped">The wrapped secret.</param>
    /// <param name="purpose">What the secret is for.</param>
    /// <returns>The secret.</returns>
    byte[] Unprotect(byte[] wrapped, string purpose);
}
