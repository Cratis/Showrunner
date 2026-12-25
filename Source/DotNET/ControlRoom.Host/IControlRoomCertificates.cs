// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// What an <see cref="IControlRoomAuthority"/> also implements when it records the certificates it issues, so that it can answer for one certificate
/// and not only for the identity in it.
/// </summary>
public interface IControlRoomCertificates
{
    /// <summary>
    /// Decides which environment a client certificate belongs to, and whether that very certificate may still be used. Only a certificate issued since
    /// the environment was last revoked is answered for, so enrolling an environment again does not bring back the certificates the revocation was meant to end.
    /// </summary>
    /// <param name="certificate">The client certificate, which the caller has already checked chains to the authority.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The id of the environment, or null when the certificate may not be used.</returns>
    Task<string?> Resolve(X509Certificate2 certificate, CancellationToken cancellationToken);
}
