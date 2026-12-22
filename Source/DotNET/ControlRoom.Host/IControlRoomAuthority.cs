// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Where the control plane gets what it needs to know an environment by its certificate and to sign what it asks of it.
/// </summary>
public interface IControlRoomAuthority
{
    /// <summary>
    /// Gets the certificate of the authority that issues every environment's certificate and the tunnel's own, with its private key. The authority is the
    /// control plane's own, not a Chronicle kernel's. Its key is ECDSA. The same instance is returned every time and the caller does not dispose it.
    /// </summary>
    /// <returns>The authority certificate.</returns>
    X509Certificate2 GetAuthority();

    /// <summary>
    /// Gets the certificate, with its private key, the control plane's tunnel endpoint presents and signs grants with. It chains to the authority; <see cref="ControlRoomCertificateAuthority.IssueServer"/> makes one. The same instance is returned until it is renewed.
    /// </summary>
    /// <returns>The certificate.</returns>
    X509Certificate2 GetSigningCertificate();

    /// <summary>
    /// Decides which environment the identity in a client certificate is, and whether it may open a tunnel at all. A revoked enrollment is refused here.
    /// </summary>
    /// <param name="identity">The identity in the certificate.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The id of the environment, or null when the identity is not one that may open a tunnel.</returns>
    Task<string?> Resolve(string identity, CancellationToken cancellationToken);
}
