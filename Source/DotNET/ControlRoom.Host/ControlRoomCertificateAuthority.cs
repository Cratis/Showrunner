// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Issues the certificates of the control room's own authority: the client certificate of an environment, and the server certificate of the
/// tunnel endpoint. The authority is a certificate the control plane holds, outside any Chronicle kernel, and it only ever signs leaf certificates.
/// </summary>
public static class ControlRoomCertificateAuthority
{
    /// <summary>
    /// Creates a new authority: a P-384 key pair and a self-signed certificate that may only sign leaf certificates.
    /// </summary>
    /// <param name="name">The name of the control plane, which is part of the subject.</param>
    /// <param name="notBefore">When the certificate becomes valid.</param>
    /// <param name="notAfter">When the certificate expires.</param>
    /// <returns>The authority certificate, with its private key.</returns>
    public static X509Certificate2 CreateAuthority(string name, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var request = new CertificateRequest($"CN=Control Room Authority ({name})", key, HashAlgorithmName.SHA384);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        using var created = request.CreateSelfSigned(notBefore, notAfter);
        return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pfx), null, X509KeyStorageFlags.Exportable);
    }

    /// <summary>
    /// Issues the client certificate of an environment for an identity.
    /// </summary>
    /// <param name="authority">The authority certificate, with its private key.</param>
    /// <param name="certificateRequest">The PKCS#10 certificate request. Only its public key is used, after its signature was checked.</param>
    /// <param name="identity">The identity, as a URI.</param>
    /// <param name="notBefore">When the certificate becomes valid.</param>
    /// <param name="notAfter">When the certificate expires.</param>
    /// <returns>The certificate, without a private key.</returns>
    /// <exception cref="InvalidControlRoomCertificateRequest">Thrown when the request is malformed, its signature is wrong or its key is too weak.</exception>
    public static X509Certificate2 IssueClient(X509Certificate2 authority, byte[] certificateRequest, string identity, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        var request = Create(authority, certificateRequest, "CN=control-room");
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ControlRoomChain.ClientAuthentication)], true));
        var names = new SubjectAlternativeNameBuilder();
        names.AddUri(ControlRoomChain.IdentityUri(identity));
        request.CertificateExtensions.Add(names.Build(true));
        return Sign(request, authority, notBefore, notAfter);
    }

    /// <summary>
    /// Issues the server certificate of the tunnel endpoint, with its private key, for a host name.
    /// </summary>
    /// <param name="authority">The authority certificate, with its private key.</param>
    /// <param name="host">The DNS name or IP address the tunnel is reached on.</param>
    /// <param name="notBefore">When the certificate becomes valid.</param>
    /// <param name="notAfter">When the certificate expires.</param>
    /// <returns>The certificate, with a new private key held in it.</returns>
    public static X509Certificate2 IssueServer(X509Certificate2 authority, string host, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN={host}", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ControlRoomChain.ServerAuthentication)], true));
        var names = new SubjectAlternativeNameBuilder();
        if (System.Net.IPAddress.TryParse(host, out var address))
        {
            names.AddIpAddress(address);
        }
        else
        {
            names.AddDnsName(host);
        }

        request.CertificateExtensions.Add(names.Build(true));
        using var issued = Sign(request, authority, notBefore, notAfter);
        using var withKey = issued.CopyWithPrivateKey(key);

        // Re-created from PKCS#12 so the key is usable by the TLS stack on every platform.
        return X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pfx), null);
    }

    /// <summary>
    /// Checks a certificate request and gets an identifier for its key, which ties a retried request to the one a certificate was issued for.
    /// </summary>
    /// <param name="certificateRequest">The PKCS#10 certificate request.</param>
    /// <returns>The identifier, or null when the request cannot be read or its key is too weak.</returns>
    public static string? RequestKey(byte[] certificateRequest)
    {
        try
        {
            var loaded = CertificateRequest.LoadSigningRequest(certificateRequest, HashAlgorithmName.SHA256);
            return IsStrong(loaded) ? Convert.ToBase64String(SHA256.HashData(loaded.PublicKey.ExportSubjectPublicKeyInfo())) : null;
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Checks whether an authority can issue a certificate for a request: the authority is valid and has its private key, the request is valid, its key is strong enough and
    /// both keys are ECDSA, which is what the authority signs with.
    /// </summary>
    /// <param name="authority">The authority certificate.</param>
    /// <param name="certificateRequest">The PKCS#10 certificate request.</param>
    /// <param name="now">The time to issue at.</param>
    /// <returns>True when the authority can issue a certificate for the request.</returns>
    internal static bool CanIssue(X509Certificate2 authority, byte[] certificateRequest, DateTimeOffset now)
    {
        if (!authority.HasPrivateKey || now < new DateTimeOffset(authority.NotBefore) || now >= new DateTimeOffset(authority.NotAfter))
        {
            return false;
        }

        try
        {
            var loaded = CertificateRequest.LoadSigningRequest(certificateRequest, HashAlgorithmName.SHA256);
            return IsStrong(loaded) && AreEcdsa(authority, loaded);
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    static bool AreEcdsa(X509Certificate2 authority, CertificateRequest request)
    {
        using var issuing = authority.GetECDsaPublicKey();
        using var requested = request.PublicKey.GetECDsaPublicKey();
        return issuing is not null && requested is not null;
    }

    static bool IsStrong(CertificateRequest request)
    {
        using var ecdsa = request.PublicKey.GetECDsaPublicKey();
        using var rsa = request.PublicKey.GetRSAPublicKey();
        return ecdsa is not null ? ecdsa.KeySize >= 256 : rsa?.KeySize >= 2048;
    }

    static CertificateRequest Create(X509Certificate2 authority, byte[] certificateRequest, string subject)
    {
        CertificateRequest loaded;
        try
        {
            loaded = CertificateRequest.LoadSigningRequest(certificateRequest, HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            throw new InvalidControlRoomCertificateRequest("the certificate request could not be read or its signature is not valid");
        }

        if (!IsStrong(loaded))
        {
            throw new InvalidControlRoomCertificateRequest("the key must be ECDSA with at least 256 bits or RSA with at least 2048 bits");
        }

        if (!AreEcdsa(authority, loaded))
        {
            throw new InvalidControlRoomCertificateRequest("the key of the request and the key of the authority must both be ECDSA");
        }

        var request = new CertificateRequest(new X500DistinguishedName(subject), loaded.PublicKey, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(loaded.PublicKey, false));
        return request;
    }

    static X509Certificate2 Sign(CertificateRequest request, X509Certificate2 authority, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7F;
        serial[0] |= 0x40;
        using var issued = request.Create(authority, notBefore, notAfter, serial);
        return X509CertificateLoader.LoadCertificate(issued.RawData);
    }
}
