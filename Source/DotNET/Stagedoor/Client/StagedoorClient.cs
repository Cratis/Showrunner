// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.Codes;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// The component's side: it makes its own key, checks the root against the code before it sends anything secret, redeems, keeps the identity and renews
/// it at half of its life, with the same key so a pin of the key stays valid.
/// </summary>
/// <param name="transport">How it reaches the authority.</param>
/// <param name="store">Where it keeps its identity.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class StagedoorClient(IEnrollmentTransport transport, IIdentityStore store, TimeProvider timeProvider)
{
    /// <summary>
    /// Enrolls with a code.
    /// </summary>
    /// <param name="text">The code, or the bundle of one code per role that a person pastes; a bundle must hold exactly one code unless <paramref name="role"/> says which to take.</param>
    /// <param name="role">The role this component enrolls as, to pick its code out of a bundle.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>How it ended.</returns>
    public async Task<EnrollmentOutcome> Enroll(string text, string? role = null, CancellationToken cancellationToken = default)
    {
        if (!EnrollmentBundle.TryParse(text, out var bundle))
        {
            return EnrollmentOutcome.NotACode;
        }

        var code = bundle.Codes.Count == 1 && role is null ? bundle.Codes[0] : bundle.Codes.FirstOrDefault(candidate => candidate.Role == role);
        if (code is null)
        {
            return EnrollmentOutcome.NotACode;
        }

        byte[] root;
        try
        {
            root = await transport.GetRoot(code.Endpoint, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
        {
            return EnrollmentOutcome.Unreachable;
        }

        if (!string.Equals(StagedoorAuthority.FingerprintOf(root), code.RootFingerprint, StringComparison.OrdinalIgnoreCase))
        {
            return EnrollmentOutcome.WrongRoot;
        }

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        IssuedIdentity? issued;
        try
        {
            issued = await transport.Redeem(code.Endpoint, code.EnrollmentId, code.Secret, key.ExportSubjectPublicKeyInfo(), cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
        {
            return EnrollmentOutcome.Unreachable;
        }

        if (issued is null)
        {
            return EnrollmentOutcome.Refused;
        }

        return await Keep(issued, root, key, code.Endpoint, code.Role) ? EnrollmentOutcome.Enrolled : EnrollmentOutcome.Untrusted;
    }

    /// <summary>
    /// Renews the identity when it is half way through its life.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>How it ended; <see cref="EnrollmentOutcome.NotDue"/> when nothing was needed.</returns>
    public async Task<EnrollmentOutcome> RenewIfDue(CancellationToken cancellationToken = default)
    {
        var current = await store.Load();
        if (current is null)
        {
            return EnrollmentOutcome.NotEnrolled;
        }

        using (current.Certificate)
        {
            var notBefore = new DateTimeOffset(current.Certificate.NotBefore);
            var notAfter = new DateTimeOffset(current.Certificate.NotAfter);
            if (timeProvider.GetUtcNow() < notBefore + ((notAfter - notBefore) / 2))
            {
                return EnrollmentOutcome.NotDue;
            }

            using var key = current.Certificate.GetECDsaPrivateKey()!;
            IssuedIdentity? issued;
            try
            {
                issued = await transport.Renew(current.Endpoint, current.Certificate, key.ExportSubjectPublicKeyInfo(), cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
            {
                return EnrollmentOutcome.Unreachable;
            }

            if (issued is null)
            {
                return EnrollmentOutcome.Refused;
            }

            if (!string.Equals(StagedoorAuthority.FingerprintOf(issued.Root), StagedoorAuthority.FingerprintOf(current.Root), StringComparison.Ordinal))
            {
                return EnrollmentOutcome.WrongRoot;
            }

            return await Keep(issued, current.Root, key, current.Endpoint, current.Role) ? EnrollmentOutcome.Enrolled : EnrollmentOutcome.Untrusted;
        }
    }

    async Task<bool> Keep(IssuedIdentity issued, byte[] root, ECDsa key, string endpoint, string role)
    {
        using var certificate = X509CertificateLoader.LoadCertificate(issued.Certificate);
        using var rootCertificate = X509CertificateLoader.LoadCertificate(root);
        var parameters = key.ExportParameters(false);
        byte[] point = [0x04, .. parameters.Q.X!, .. parameters.Q.Y!];
        if (!StagedoorVerifier.ChainsTo(certificate, rootCertificate, timeProvider.GetUtcNow())
            || !certificate.GetPublicKey().AsSpan().SequenceEqual(point)
            || !StagedoorVerifier.RoleOf(certificate).Equals(role, StringComparison.Ordinal))
        {
            return false;
        }

        using var withKey = certificate.CopyWithPrivateKey(key);
        await store.Save(new(withKey, root, endpoint, role));
        return true;
    }
}
