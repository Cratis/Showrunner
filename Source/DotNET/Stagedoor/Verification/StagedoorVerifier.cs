// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Stagedoor.Storage;

namespace Cratis.Showrunner.Stagedoor.Verification;

/// <summary>
/// Decides whether a presented certificate is admitted: it chains to the root, is inside its validity, names an identity in the trust domain, and the
/// authority still stands behind it (neither the certificate nor its enrollment is revoked). The identity comes from the certificate, never from the request.
/// </summary>
/// <param name="store">Where the authority remembers.</param>
/// <param name="trustDomain">The trust domain.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class StagedoorVerifier(IStagedoorStore store, string trustDomain, TimeProvider timeProvider)
{
    /// <summary>
    /// Gets whether a certificate chains directly to a root at a moment, with nothing else trusted.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <param name="root">The root.</param>
    /// <param name="at">The moment.</param>
    /// <returns>True when it does.</returns>
    public static bool ChainsTo(X509Certificate2 certificate, X509Certificate2 root, DateTimeOffset at)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = at.UtcDateTime;
        return chain.Build(certificate) && chain.ChainElements.Count == 2 && chain.ChainElements[1].Certificate.Thumbprint == root.Thumbprint;
    }

    /// <summary>
    /// Reads the role a certificate names, or an empty string when it names none.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The role.</returns>
    public static string RoleOf(X509Certificate2 certificate) => StagedoorIdentity.TryParse(UriOf(certificate), out var identity) ? identity.Role : string.Empty;

    /// <summary>
    /// Verifies a certificate.
    /// </summary>
    /// <param name="certificate">The certificate, or null when the peer presented none.</param>
    /// <returns>The <see cref="Admission"/>.</returns>
    public async Task<Admission> Verify(X509Certificate2? certificate)
    {
        if (certificate is null)
        {
            return Admission.Refused("no certificate");
        }

        var root = await store.GetRoot();
        if (root is null)
        {
            return Admission.Refused("no root");
        }

        using var rootCertificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(root.Certificate));
        var now = timeProvider.GetUtcNow();
        if (!ChainsTo(certificate, rootCertificate, now))
        {
            return Admission.Refused("not chained");
        }

        if (!StagedoorIdentity.TryParse(UriOf(certificate), out var identity) || identity.TrustDomain != trustDomain)
        {
            return Admission.Refused("wrong identity");
        }

        var issued = await store.FindIssued(certificate.SerialNumber);
        if (issued is null)
        {
            return Admission.Refused("not issued");
        }

        if (issued.Revoked)
        {
            return Admission.Refused("certificate revoked");
        }

        if (issued.Environment != identity.Environment || issued.Role != identity.Role)
        {
            return Admission.Refused("identity mismatch");
        }

        var enrollment = await store.FindEnrollment(issued.EnrollmentId);
        return enrollment?.Revoked != false ? Admission.Refused("enrollment revoked") : new(true, identity, string.Empty);
    }

    /// <summary>
    /// Reads the URI a certificate names as its subject alternative name.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The URI, or null when it names none.</returns>
    static string? UriOf(X509Certificate2 certificate)
    {
        var extension = certificate.Extensions.FirstOrDefault(candidate => candidate.Oid?.Value == "2.5.29.17");
        if (extension is null)
        {
            return null;
        }

        try
        {
            var names = new System.Formats.Asn1.AsnReader(extension.RawData, System.Formats.Asn1.AsnEncodingRules.DER).ReadSequence();
            var uriTag = new System.Formats.Asn1.Asn1Tag(System.Formats.Asn1.TagClass.ContextSpecific, 6);
            while (names.HasData)
            {
                if (names.PeekTag().HasSameClassAndValue(uriTag))
                {
                    return names.ReadCharacterString(System.Formats.Asn1.UniversalTagNumber.IA5String, uriTag);
                }

                names.ReadEncodedValue();
            }
        }
        catch (System.Formats.Asn1.AsnContentException)
        {
            return null;
        }

        return null;
    }
}
