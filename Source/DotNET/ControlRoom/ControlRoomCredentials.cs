// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What redeeming a code gives a control room: its certificate and key, and the authority it trusts. The key never leaves the environment.
/// </summary>
/// <param name="CertificatePem">The issued certificate.</param>
/// <param name="PrivateKeyPem">The private key of the certificate, as PKCS#8.</param>
/// <param name="AuthorityPem">The authority certificate, without a key.</param>
/// <param name="Identity">The identity in the certificate.</param>
/// <param name="Serial">The serial number of the certificate.</param>
/// <param name="NotAfter">When the certificate expires.</param>
/// <param name="Endpoint">The public endpoint of the authority.</param>
public record ControlRoomCredentials(string CertificatePem, string PrivateKeyPem, string AuthorityPem, string Identity, string Serial, DateTimeOffset NotAfter, string Endpoint)
{
    /// <summary>
    /// Gets the certificate with its private key, ready to present when the tunnel is opened.
    /// </summary>
    /// <returns>The certificate. The caller disposes it.</returns>
    public X509Certificate2 LoadCertificate()
    {
        using var certificate = X509Certificate2.CreateFromPem(CertificatePem, PrivateKeyPem);

        // A key that came from PEM cannot be used for TLS on every platform until it is round-tripped through a PFX.
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pkcs12), null);
    }

    /// <summary>
    /// Gets the authority certificate.
    /// </summary>
    /// <returns>The certificate. The caller disposes it.</returns>
    public X509Certificate2 LoadAuthority() => X509CertificateLoader.LoadCertificate(System.Text.Encoding.ASCII.GetBytes(AuthorityPem));

    /// <inheritdoc/>
    public override string ToString() => $"ControlRoomCredentials {{ Identity = {Identity}, Serial = {Serial}, NotAfter = {NotAfter:O}, PrivateKey = *** }}";
}
