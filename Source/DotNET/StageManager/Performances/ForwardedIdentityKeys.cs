// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Generates, renews and rotates what AuthProxy and the application of a Performance share: the key forwarded identity is signed with and the certificates of the HTTPS hop between them.
/// </summary>
public static class ForwardedIdentityKeys
{
    /// <summary>
    /// How long a certificate authority is valid.
    /// </summary>
    public static readonly TimeSpan AuthorityLifetime = TimeSpan.FromDays(5 * 365);

    /// <summary>
    /// How long the certificate of the application or of AuthProxy is valid.
    /// </summary>
    public static readonly TimeSpan CertificateLifetime = TimeSpan.FromDays(365);

    /// <summary>
    /// How long before it expires a certificate is renewed.
    /// </summary>
    public static readonly TimeSpan RenewBefore = TimeSpan.FromDays(30);

    /// <summary>
    /// How many replaced keys the application accepts at most: it takes eight keys, the current one and seven it replaced.
    /// </summary>
    internal const int MaximumPrevious = 7;
    const int SecretSizeInBytes = 32;
    const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";
    const string ClientAuthentication = "1.3.6.1.5.5.7.3.2";

    /// <summary>
    /// Makes sure a Performance has the material, renewing certificates that are about to expire and replacing everything when <paramref name="rotate"/> is set.
    /// </summary>
    /// <param name="existing">The material that is stored, or null when there is none.</param>
    /// <param name="rotation">The rotation counter the material is for, part of the key id.</param>
    /// <param name="rotate">Whether the rotation counter was raised.</param>
    /// <param name="retainPrevious">How many replaced keys and authorities stay trusted.</param>
    /// <param name="hosts">The names the certificates are issued for.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The material to store.</returns>
    public static ForwardedIdentityMaterial Ensure(ForwardedIdentityMaterial? existing, int rotation, bool rotate, int retainPrevious, BackendHosts hosts, DateTimeOffset now)
    {
        var retain = Math.Clamp(retainPrevious, 0, MaximumPrevious);
        if (existing is null)
        {
            return new(NewKey(rotation), [], Issue(NewAuthority(hosts, now), [], hosts, now));
        }

        if (rotate)
        {
            var authority = NewAuthority(hosts, now);
            return new(
                NewKey(rotation),
                [.. new[] { existing.Current }.Concat(existing.Previous).Take(retain)],
                Issue(authority, Replaced(existing.Certificates, retain), hosts, now));
        }

        return new(existing.Current, [.. existing.Previous.Take(retain)], Renew(existing.Certificates, retain, hosts, now));
    }

    /// <summary>
    /// Gets when a certificate expires.
    /// </summary>
    /// <param name="certificatePem">The certificate in PEM.</param>
    /// <returns>When it expires.</returns>
    public static DateTimeOffset ExpiresAt(string certificatePem)
    {
        using var certificate = X509Certificate2.CreateFromPem(certificatePem);
        return new(certificate.NotAfter.ToUniversalTime(), TimeSpan.Zero);
    }

    /// <summary>
    /// Makes a new shared key.
    /// </summary>
    /// <param name="rotation">The rotation the key belongs to, which its id starts with.</param>
    /// <returns>The key.</returns>
    internal static ForwardedIdentityKey NewKey(int rotation) =>
        new($"k{rotation}-{Base64Url(RandomNumberGenerator.GetBytes(6))}", Convert.ToBase64String(RandomNumberGenerator.GetBytes(SecretSizeInBytes)));

    /// <summary>
    /// Makes a certificate authority that only signs leaf certificates.
    /// </summary>
    /// <param name="name">What the authority is called.</param>
    /// <param name="now">The time.</param>
    /// <returns>The authority, with its key.</returns>
    internal static CertificateMaterial NewAuthority(string name, DateTimeOffset now)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(CommonName(name), key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(certificateAuthority: true, hasPathLengthConstraint: true, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, critical: true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, critical: false));
        using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.Add(AuthorityLifetime));
        return new(certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }

    /// <summary>
    /// Issues a server certificate for a set of names.
    /// </summary>
    /// <param name="authority">The authority that signs it.</param>
    /// <param name="dnsNames">The names it is valid for, the first being its common name.</param>
    /// <param name="now">The time.</param>
    /// <returns>The certificate, with its key.</returns>
    internal static CertificateMaterial IssueServerCertificate(CertificateMaterial authority, IReadOnlyList<string> dnsNames, DateTimeOffset now) =>
        IssueCertificate(authority, dnsNames, ServerAuthentication, now);

    static BackendCertificates Renew(BackendCertificates certificates, int retain, BackendHosts hosts, DateTimeOffset now)
    {
        // The authority must outlive every certificate it issues, so it is replaced a full certificate lifetime ahead.
        if (ExpiresAt(certificates.Authority.CertificatePem) - now < CertificateLifetime + RenewBefore)
        {
            return Issue(NewAuthority(hosts, now), Replaced(certificates, retain), hosts, now);
        }

        var renewed = certificates with { PreviousAuthorities = [.. certificates.PreviousAuthorities.Take(retain)] };
        if (ExpiresAt(certificates.Application.CertificatePem) - now < RenewBefore)
        {
            renewed = renewed with { Application = IssueCertificate(certificates.Authority, hosts.Application, ServerAuthentication, now) };
        }

        if (ExpiresAt(certificates.AuthProxy.CertificatePem) - now < RenewBefore)
        {
            renewed = renewed with { AuthProxy = IssueCertificate(certificates.Authority, hosts.AuthProxy, ClientAuthentication, now) };
        }

        return renewed;
    }

    static string[] Replaced(BackendCertificates certificates, int retain) =>
        [.. new[] { certificates.Authority.CertificatePem }.Concat(certificates.PreviousAuthorities).Take(retain)];

    static BackendCertificates Issue(CertificateMaterial authority, IReadOnlyList<string> previousAuthorities, BackendHosts hosts, DateTimeOffset now) =>
        new(
            authority,
            previousAuthorities,
            IssueCertificate(authority, hosts.Application, ServerAuthentication, now),
            IssueCertificate(authority, hosts.AuthProxy, ClientAuthentication, now));

    static CertificateMaterial NewAuthority(BackendHosts hosts, DateTimeOffset now) => NewAuthority(hosts.Authority, now);

    static CertificateMaterial IssueCertificate(CertificateMaterial authority, IReadOnlyList<string> dnsNames, string usage, DateTimeOffset now)
    {
        using var authorityCertificate = X509Certificate2.CreateFromPem(authority.CertificatePem);
        using var authorityKey = ECDsa.Create();
        authorityKey.ImportFromPem(authority.PrivateKeyPem);

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(CommonName(dnsNames[0]), key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(certificateAuthority: false, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(usage)], critical: false));
        var alternativeNames = new SubjectAlternativeNameBuilder();
        foreach (var name in dnsNames)
        {
            alternativeNames.AddDnsName(name);
        }

        request.CertificateExtensions.Add(alternativeNames.Build());
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, critical: false));
        request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(authorityCertificate, includeKeyIdentifier: true, includeIssuerAndSerial: false));

        var notAfter = now.Add(CertificateLifetime);
        var authorityExpires = new DateTimeOffset(authorityCertificate.NotAfter.ToUniversalTime(), TimeSpan.Zero);
        using var certificate = request.Create(
            authorityCertificate.SubjectName,
            X509SignatureGenerator.CreateForECDsa(authorityKey),
            now.AddMinutes(-5),
            notAfter < authorityExpires ? notAfter : authorityExpires,
            SerialNumber());
        return new(certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }

    static X500DistinguishedName CommonName(string name)
    {
        var builder = new X500DistinguishedNameBuilder();
        builder.AddCommonName(name);
        return builder.Build();
    }

    static byte[] SerialNumber()
    {
        var serial = RandomNumberGenerator.GetBytes(16);

        // A positive serial number in its shortest encoding: the leading bit is the sign, and a leading zero byte would be padding.
        serial[0] = (byte)((serial[0] & 0x3F) | 0x40);
        return serial;
    }

    static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
