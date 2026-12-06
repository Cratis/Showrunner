// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.Client;

namespace Cratis.Showrunner.Stagedoor.given;

/// <summary>
/// A transport that calls an authority directly, and remembers what it was asked.
/// </summary>
/// <param name="authority">The authority.</param>
public sealed class AuthorityTransport(StagedoorAuthority authority) : IEnrollmentTransport
{
    /// <summary>
    /// Gets how many redemptions were attempted.
    /// </summary>
    public int Redemptions { get; private set; }

    /// <summary>
    /// Gets or sets the root to present instead of the authority's, to play an impostor.
    /// </summary>
    public byte[]? RootOverride { get; set; }

    /// <inheritdoc/>
    public async Task<byte[]> GetRoot(string endpoint, CancellationToken cancellationToken) => RootOverride ?? await authority.GetRootCertificate();

    /// <inheritdoc/>
    public async Task<IssuedIdentity?> Redeem(string endpoint, Guid enrollmentId, string secret, byte[] publicKey, CancellationToken cancellationToken)
    {
        Redemptions++;
        return (await authority.Redeem(enrollmentId, secret, publicKey)).Identity;
    }

    /// <inheritdoc/>
    public async Task<IssuedIdentity?> Renew(string endpoint, X509Certificate2 current, byte[] publicKey, CancellationToken cancellationToken) =>
        (await authority.Renew(current, publicKey)).Identity;
}
#endif
