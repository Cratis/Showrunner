// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using Cratis.Showrunner.Stagedoor.Codes;
using Cratis.Showrunner.Stagedoor.Storage;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// The authority: it makes enrollments, issues short-lived identities for them, renews and revokes. It never sees a component's private key.
/// </summary>
/// <param name="store">Where it remembers.</param>
/// <param name="protection">What wraps the root key.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="options">The settings.</param>
public sealed class StagedoorAuthority(IStagedoorStore store, IRootKeyProtection protection, TimeProvider timeProvider, StagedoorAuthorityOptions options)
{
    const string RootPurpose = "stagedoor-root";
    const string ClientAuthentication = "1.3.6.1.5.5.7.3.2";
    const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";

    /// <summary>
    /// Gets the fingerprint a code carries for a root certificate.
    /// </summary>
    /// <param name="certificate">The certificate, DER.</param>
    /// <returns>The SHA-256 as hex.</returns>
    public static string FingerprintOf(byte[] certificate) => Convert.ToHexString(SHA256.HashData(certificate));

    /// <summary>
    /// Gets the root certificate, making the root the first time.
    /// </summary>
    /// <returns>The certificate, DER.</returns>
    public async Task<byte[]> GetRootCertificate() => Convert.FromBase64String((await GetOrCreateRoot()).Certificate);

    /// <summary>
    /// Makes an enrollment for one role of an environment.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="role">The role.</param>
    /// <param name="createdBy">Who asked.</param>
    /// <returns>The code. It is shown once; only a hash of its secret is kept.</returns>
    /// <exception cref="ArgumentException">Thrown when the environment is empty or the role is not well formed.</exception>
    public async Task<EnrollmentCode> CreateEnrollment(Guid environment, string role, string createdBy)
    {
        if (environment == Guid.Empty || !StagedoorRole.IsValid(role))
        {
            throw new ArgumentException("An enrollment needs an environment and a well formed role.");
        }

        var root = await GetRootCertificate();
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var id = Guid.NewGuid();
        var now = timeProvider.GetUtcNow();
        await store.AddEnrollment(new(id, environment, role, Hash(secret), now, now + options.EnrollmentLifetime, createdBy, false, false));
        return new(options.Endpoint, FingerprintOf(root), id, secret, role);
    }

    /// <summary>
    /// Makes one enrollment per role and puts them in one bundle.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="roles">The roles.</param>
    /// <param name="createdBy">Who asked.</param>
    /// <returns>The bundle.</returns>
    public async Task<EnrollmentBundle> CreateBundle(Guid environment, IEnumerable<string> roles, string createdBy)
    {
        var codes = new List<EnrollmentCode>();
        foreach (var role in roles.Distinct(StringComparer.Ordinal))
        {
            codes.Add(await CreateEnrollment(environment, role, createdBy));
        }

        return new(codes);
    }

    /// <summary>
    /// Redeems an enrollment: issues the first identity of its role.
    /// </summary>
    /// <param name="enrollmentId">The enrollment.</param>
    /// <param name="secret">The one-time secret.</param>
    /// <param name="publicKey">The public key of the component, as SubjectPublicKeyInfo.</param>
    /// <returns>The issuance.</returns>
    public async Task<Issuance> Redeem(Guid enrollmentId, string secret, byte[] publicKey)
    {
        var enrollment = await store.FindEnrollment(enrollmentId);
        if (enrollment is null)
        {
            return Refused(Refusal.UnknownEnrollment);
        }

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Hash(secret ?? string.Empty)), Encoding.UTF8.GetBytes(enrollment.SecretHash)))
        {
            return Refused(Refusal.WrongSecret);
        }

        if (enrollment.Revoked)
        {
            return Refused(Refusal.Revoked);
        }

        if (enrollment.Redeemed)
        {
            return Refused(Refusal.AlreadyRedeemed);
        }

        if (timeProvider.GetUtcNow() >= enrollment.ExpiresAt)
        {
            return Refused(Refusal.Expired);
        }

        if (!TryReadKey(publicKey, out _))
        {
            return Refused(Refusal.UnacceptableKey);
        }

        if (!await store.TryRedeem(enrollmentId))
        {
            return Refused(Refusal.AlreadyRedeemed);
        }

        return new(await Issue(enrollment, publicKey), Refusal.None);
    }

    /// <summary>
    /// Renews an identity. The caller has presented the certificate over a connection the verifier admitted; it is checked again here, so a revoked
    /// environment or enrollment cannot renew.
    /// </summary>
    /// <param name="presented">The certificate the caller presented.</param>
    /// <param name="publicKey">The public key to issue for. Keeping the key keeps its pin.</param>
    /// <returns>The issuance.</returns>
    public async Task<Issuance> Renew(X509Certificate2 presented, byte[] publicKey)
    {
        var admission = await new StagedoorVerifier(store, options.TrustDomain, timeProvider).Verify(presented);
        if (!admission.Admitted || admission.Identity is not { } identity)
        {
            return Refused(Refusal.NotAdmitted);
        }

        if (!TryReadKey(publicKey, out _))
        {
            return Refused(Refusal.UnacceptableKey);
        }

        var issued = await store.FindIssued(presented.SerialNumber);
        var enrollment = issued is null ? null : await store.FindEnrollment(issued.EnrollmentId);
        if (enrollment?.Revoked != false || enrollment.Environment != identity.Environment)
        {
            return Refused(Refusal.Revoked);
        }

        return new(await Issue(enrollment, publicKey), Refusal.None);
    }

    /// <summary>
    /// Revokes everything of an environment: its enrollments and every certificate it holds. It cannot renew, and the verifier stops admitting it.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>A task.</returns>
    public async Task Revoke(Guid environment)
    {
        foreach (var enrollment in await store.ListEnrollments(environment))
        {
            await store.RevokeEnrollment(enrollment.Id);
        }

        foreach (var issued in await store.ListIssued(environment))
        {
            await store.RevokeIssued(issued.Serial);
        }
    }

    /// <summary>
    /// Hashes a secret for keeping.
    /// </summary>
    /// <param name="secret">The secret.</param>
    /// <returns>The hash.</returns>
    static string Hash(string secret) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>
    /// Makes the answer for a refusal.
    /// </summary>
    /// <param name="refusal">The reason.</param>
    /// <returns>The issuance.</returns>
    static Issuance Refused(Refusal refusal) => new(null, refusal);

    /// <summary>
    /// Reads a public key, accepting only P-256.
    /// </summary>
    /// <param name="publicKey">The key, as SubjectPublicKeyInfo.</param>
    /// <param name="key">The key, when acceptable.</param>
    /// <returns>True when acceptable.</returns>
    static bool TryReadKey(byte[] publicKey, out ECDsa key)
    {
        key = default!;
        try
        {
            var candidate = ECDsa.Create();
            candidate.ImportSubjectPublicKeyInfo(publicKey, out _);
            if (candidate.KeySize != 256)
            {
                candidate.Dispose();
                return false;
            }

            key = candidate;
            return true;
        }
        catch (Exception exception) when (exception is CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    async Task<RootRecord> GetOrCreateRoot()
    {
        if (await store.GetRoot() is { } existing)
        {
            return existing;
        }

        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest($"CN=Stagedoor {options.TrustDomain}", key, HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 1, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
            var now = timeProvider.GetUtcNow();
            using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now + options.RootLifetime);
            var record = new RootRecord(
                Convert.ToBase64String(protection.Protect(key.ExportPkcs8PrivateKey(), RootPurpose)),
                Convert.ToBase64String(certificate.RawData),
                new DateTimeOffset(certificate.NotAfter));
            return await store.TryCreateRoot(record) ? record : (await store.GetRoot())!;
        }
    }

    async Task<IssuedIdentity> Issue(EnrollmentRecord enrollment, byte[] publicKey)
    {
        var root = await GetOrCreateRoot();
        var pkcs8 = protection.Unprotect(Convert.FromBase64String(root.WrappedPrivateKey), RootPurpose);
        try
        {
            using var rootKey = ECDsa.Create();
            rootKey.ImportPkcs8PrivateKey(pkcs8, out _);
            using var rootCertificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(root.Certificate));
            using var subjectKey = ECDsa.Create();
            subjectKey.ImportSubjectPublicKeyInfo(publicKey, out _);
            var identity = new StagedoorIdentity(options.TrustDomain, enrollment.Environment, enrollment.Role);
            var request = new CertificateRequest(new X500DistinguishedName($"CN={enrollment.Environment:D}-{enrollment.Role}"), new PublicKey(subjectKey), HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ClientAuthentication), new Oid(ServerAuthentication)], false));
            var names = new SubjectAlternativeNameBuilder();
            names.AddUri(new Uri(identity.Format()));
            request.CertificateExtensions.Add(names.Build(true));

            var now = timeProvider.GetUtcNow();
            var notBefore = now.AddMinutes(-5);
            var notAfter = now + options.CertificateLifetime;
            var serial = RandomNumberGenerator.GetBytes(16);
            serial[0] = (byte)((serial[0] & 0x7F) | 0x40);
            using var certificate = request.Create(rootCertificate.SubjectName, X509SignatureGenerator.CreateForECDsa(rootKey), notBefore, notAfter, serial);
            await store.AddIssued(new(certificate.SerialNumber, enrollment.Id, enrollment.Environment, enrollment.Role, notBefore, notAfter, false));
            return new(certificate.RawData, rootCertificate.RawData, notBefore, notAfter);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(pkcs8);
        }
    }
}
