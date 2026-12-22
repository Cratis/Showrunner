// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// The authority's certificate and private key as PEM, which is how a Secret or a file keeps them.
/// </summary>
/// <param name="CertificatePem">The certificate.</param>
/// <param name="PrivateKeyPem">The PKCS#8 private key.</param>
public record ControlRoomKeys(string CertificatePem, string PrivateKeyPem)
{
    /// <summary>
    /// Makes the keys of a certificate that has its private key.
    /// </summary>
    /// <param name="authority">The authority certificate with its private key.</param>
    /// <returns>The keys to keep.</returns>
    /// <exception cref="InvalidOperationException">The certificate has no private key.</exception>
    public static ControlRoomKeys From(X509Certificate2 authority)
    {
        using var key = (System.Security.Cryptography.AsymmetricAlgorithm?)authority.GetECDsaPrivateKey() ?? authority.GetRSAPrivateKey()
            ?? throw new InvalidOperationException("The authority has no private key to keep.");
        return new(authority.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }

    /// <summary>
    /// Reads the authority back.
    /// </summary>
    /// <returns>The certificate with its private key.</returns>
    public X509Certificate2 ToCertificate() => X509Certificate2.CreateFromPem(CertificatePem, PrivateKeyPem);

    /// <inheritdoc/>
    public override string ToString() => "ControlRoomKeys { PrivateKeyPem = *** }";
}
