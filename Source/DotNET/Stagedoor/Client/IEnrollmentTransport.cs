// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Stagedoor.Authority;

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// How a component reaches the authority. <see cref="HttpEnrollmentTransport"/> speaks https; a spec uses the authority directly.
/// </summary>
public interface IEnrollmentTransport
{
    /// <summary>
    /// Gets the root certificate the authority presents.
    /// </summary>
    /// <param name="endpoint">The authority.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The root, DER.</returns>
    Task<byte[]> GetRoot(string endpoint, CancellationToken cancellationToken);

    /// <summary>
    /// Redeems an enrollment.
    /// </summary>
    /// <param name="endpoint">The authority.</param>
    /// <param name="enrollmentId">The enrollment.</param>
    /// <param name="secret">The one-time secret.</param>
    /// <param name="publicKey">The public key, as SubjectPublicKeyInfo.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The identity, or null when refused.</returns>
    Task<IssuedIdentity?> Redeem(string endpoint, Guid enrollmentId, string secret, byte[] publicKey, CancellationToken cancellationToken);

    /// <summary>
    /// Renews an identity over a connection that presents the current certificate.
    /// </summary>
    /// <param name="endpoint">The authority.</param>
    /// <param name="current">The current identity, with its private key.</param>
    /// <param name="publicKey">The public key to issue for.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The identity, or null when refused.</returns>
    Task<IssuedIdentity?> Renew(string endpoint, X509Certificate2 current, byte[] publicKey, CancellationToken cancellationToken);
}
