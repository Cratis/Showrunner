// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Asks an <see cref="IControlRoomAuthority"/> about a certificate.
/// </summary>
public static class ControlRoomAuthorityExtensions
{
    /// <summary>
    /// Decides which environment a client certificate belongs to and whether it may be used: by the certificate itself when the authority records what
    /// it issues (<see cref="IControlRoomCertificates"/>), and otherwise by the identity in it.
    /// </summary>
    /// <param name="authority">The <see cref="IControlRoomAuthority"/>.</param>
    /// <param name="certificate">The client certificate, which the caller has already checked chains to the authority.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The id of the environment, or null when the certificate may not be used.</returns>
    public static Task<string?> ResolveCertificate(this IControlRoomAuthority authority, X509Certificate2 certificate, CancellationToken cancellationToken)
    {
        if (authority is IControlRoomCertificates certificates)
        {
            return certificates.Resolve(certificate, cancellationToken);
        }

        return ControlRoomChain.GetIdentity(certificate) is { } identity ? authority.Resolve(identity, cancellationToken) : Task.FromResult<string?>(null);
    }
}
