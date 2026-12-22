// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.StageManager.Understudies.Keys;

/// <summary>
/// Additional trust anchors and intermediates for the Vault's TLS certificate.
/// </summary>
internal sealed class VaultCaBundle : IDisposable
{
    readonly X509Certificate2Collection _roots = [];
    readonly X509Certificate2Collection _intermediates = [];

    /// <summary>
    /// Gets why the last certificate was refused, if any.
    /// </summary>
    public string? Rejection { get; private set; }

    /// <summary>
    /// Reads the public certificates in the bundle. At least one root is required.
    /// </summary>
    /// <param name="pem">The bundle in PEM form.</param>
    /// <returns>The additional trust for the Vault.</returns>
    /// <exception cref="InvalidVaultCaBundle">The bundle is malformed or lacks a root.</exception>
    public static VaultCaBundle FromPem(string pem)
    {
        EnsureCertificatePem(pem);
        var certificates = new X509Certificate2Collection();
        try
        {
            certificates.ImportFromPem(pem);
        }
        catch (CryptographicException)
        {
            throw new InvalidVaultCaBundle("The Vault CA bundle is not a bundle of PEM certificates.");
        }

        var bundle = new VaultCaBundle();
        foreach (var certificate in certificates)
        {
            var destination = certificate.SubjectName.RawData.AsSpan().SequenceEqual(certificate.IssuerName.RawData)
                ? bundle._roots
                : bundle._intermediates;
            destination.Add(certificate);
        }

        if (bundle._roots.Count == 0)
        {
            bundle.Dispose();
            throw new InvalidVaultCaBundle("The Vault CA bundle must include a self-signed root certificate.");
        }

        return bundle;
    }

    /// <summary>
    /// Keeps system trust and retries only chain errors with the additional anchors.
    /// </summary>
    /// <param name="certificate">The server certificate.</param>
    /// <param name="chain">The chain built by the TLS stack.</param>
    /// <param name="errors">The system validation result.</param>
    /// <returns>Whether the certificate is trusted for the requested host.</returns>
    public bool Trusts(X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        Rejection = null;
        if (errors == SslPolicyErrors.None)
        {
            return true;
        }

        if (errors != SslPolicyErrors.RemoteCertificateChainErrors || certificate is not X509Certificate2 server || chain is null)
        {
            Rejection = errors.ToString();
            return false;
        }

        using var custom = new X509Chain();
        var policy = custom.ChainPolicy;
        policy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        policy.CustomTrustStore.AddRange(_roots);
        policy.ExtraStore.AddRange(_intermediates);
        policy.ExtraStore.AddRange(chain.ChainPolicy.ExtraStore);
        policy.RevocationMode = chain.ChainPolicy.RevocationMode;
        policy.RevocationFlag = chain.ChainPolicy.RevocationFlag;
        policy.VerificationFlags = X509VerificationFlags.NoFlag;
        policy.DisableCertificateDownloads = true;
        policy.ApplicationPolicy.Add(new Oid("1.3.6.1.5.5.7.3.1")); // TLS server authentication
        try
        {
            if (custom.Build(server))
            {
                return true;
            }

            Rejection = string.Join(", ", custom.ChainStatus.Select(status => status.Status));
            return false;
        }
        finally
        {
            foreach (var element in custom.ChainElements)
            {
                element.Certificate.Dispose();
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var certificate in _roots)
        {
            certificate.Dispose();
        }

        foreach (var certificate in _intermediates)
        {
            certificate.Dispose();
        }
    }

    static void EnsureCertificatePem(ReadOnlySpan<char> pem)
    {
        // ImportFromPem ignores what it does not recognize. Comments around the certificates are fine, but a malformed
        // block, or one that is not a certificate, is refused even when another block is valid.
        while (PemEncoding.TryFind(pem, out var fields))
        {
            EnsureOnlyComments(pem[..fields.Location.Start]);
            if (pem[fields.Label] is not "CERTIFICATE")
            {
                throw new InvalidVaultCaBundle("The Vault CA bundle is not a bundle of PEM certificates.");
            }

            pem = pem[fields.Location.End..];
        }

        EnsureOnlyComments(pem);
    }

    static void EnsureOnlyComments(ReadOnlySpan<char> text)
    {
        if (text.Contains("-----", StringComparison.Ordinal))
        {
            throw new InvalidVaultCaBundle("The Vault CA bundle is not a bundle of PEM certificates.");
        }
    }
}
