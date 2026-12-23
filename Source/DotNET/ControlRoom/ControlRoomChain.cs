// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Checks certificates against the one certificate authority an enrollment trusts. No system store, no network and no revocation fetch is involved:
/// what the authority issued is trusted, and revoking an enrollment is the authority's decision, taken when the next certificate is asked for.
/// </summary>
public static class ControlRoomChain
{
    /// <summary>The extended key usage of a certificate that identifies a client.</summary>
    public const string ClientAuthentication = "1.3.6.1.5.5.7.3.2";

    /// <summary>The extended key usage of a certificate that identifies a server.</summary>
    public const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";

    /// <summary>The prefix of the URI that carries the name of an environment in its certificate.</summary>
    public const string EnvironmentIdentityPrefix = "spiffe://showrunner/control-room/";

    /// <summary>
    /// Gets the SHA-256 fingerprint of a certificate, as lowercase hex, the way an enrollment code carries it.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The fingerprint.</returns>
    public static string Fingerprint(X509Certificate2 certificate) => Convert.ToHexString(SHA256.HashData(certificate.RawData)).ToLowerInvariant();

    /// <summary>
    /// Gets the URI a certificate carries an identity as. The name of an environment is a DNS label, which is not a URI by itself, so it is put under
    /// <see cref="EnvironmentIdentityPrefix"/>; an identity that already is an absolute URI is carried as it is.
    /// </summary>
    /// <param name="identity">The identity.</param>
    /// <returns>The URI.</returns>
    public static Uri IdentityUri(string identity) =>
        Uri.TryCreate(identity, UriKind.Absolute, out var uri) ? uri : new(EnvironmentIdentityPrefix + identity);

    /// <summary>
    /// Gets the identity a certificate carries: the URI in its subject alternative name, or the name of the environment when the URI is the one
    /// <see cref="IdentityUri"/> makes of it.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The identity, or null when there is none.</returns>
    public static string? GetIdentity(X509Certificate2 certificate)
    {
        var extension = certificate.Extensions["2.5.29.17"];
        if (extension is null)
        {
            return null;
        }

        try
        {
            var names = new AsnReader(extension.RawData, AsnEncodingRules.DER).ReadSequence();
            var uriTag = new Asn1Tag(TagClass.ContextSpecific, 6);
            while (names.HasData)
            {
                if (names.PeekTag() == uriTag)
                {
                    var uri = names.ReadCharacterString(UniversalTagNumber.IA5String, uriTag);
                    return uri.StartsWith(EnvironmentIdentityPrefix, StringComparison.Ordinal) ? uri[EnvironmentIdentityPrefix.Length..] : uri;
                }

                names.ReadEncodedValue();
            }
        }
        catch (AsnContentException)
        {
            // Not a name this reads.
        }

        return null;
    }

    /// <summary>
    /// Checks that a certificate was issued by the authority, is valid at a moment and is usable for a purpose.
    /// </summary>
    /// <param name="certificate">The certificate to check.</param>
    /// <param name="authority">The authority certificate. Only its public part is used.</param>
    /// <param name="at">The moment to check validity at.</param>
    /// <param name="requiredUsage">The extended key usage the certificate must carry, <see cref="ClientAuthentication"/> or <see cref="ServerAuthentication"/>.</param>
    /// <returns>True when the certificate chains to the authority and is valid and usable for the purpose.</returns>
    public static bool ChainsTo(X509Certificate2 certificate, X509Certificate2 authority, DateTimeOffset at, string requiredUsage)
    {
        if (!HasUsage(certificate, requiredUsage))
        {
            return false;
        }

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(authority);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid(requiredUsage));
        chain.ChainPolicy.VerificationTime = at.UtcDateTime;
        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
        return chain.Build(certificate)
            && chain.ChainElements.Count >= 2
            && chain.ChainElements[^1].Certificate.RawData.AsSpan().SequenceEqual(authority.RawData);
    }

    static bool HasUsage(X509Certificate2 certificate, string usage) =>
        certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().Any(_ => _.EnhancedKeyUsages.OfType<Oid>().Any(oid => oid.Value == usage));
}
