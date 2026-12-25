// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// The control plane's enrollment authority: redeems a code once for a client certificate, and renews that certificate for as long as the identity
/// is still allowed to open a tunnel. It speaks the same requests as Chronicle's federation authority, so an environment enrolls the same way
/// whichever one gave it its code.
/// </summary>
/// <param name="authority">The <see cref="IControlRoomAuthority"/>.</param>
/// <param name="enrollments">The <see cref="IControlRoomEnrollments"/>.</param>
/// <param name="options">The <see cref="ControlRoomAuthorityOptions"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>, when the host gives one.</param>
public class ControlRoomEnrollmentAuthority(IControlRoomAuthority authority, IControlRoomEnrollments enrollments, ControlRoomAuthorityOptions options, TimeProvider timeProvider, ILogger<ControlRoomEnrollmentAuthority>? logger = null)
{
    static readonly TimeSpan _clockSkew = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Redeems a code.
    /// </summary>
    /// <param name="enrollmentId">The id of the enrollment.</param>
    /// <param name="secret">The secret in the code.</param>
    /// <param name="certificateRequest">The PKCS#10 certificate request.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomIssuance"/>.</returns>
    public async Task<ControlRoomIssuance> Redeem(string enrollmentId, string secret, byte[] certificateRequest, CancellationToken cancellationToken)
    {
        // The request is checked before the code is spent, so a bad request does not burn it.
        if (!ControlRoomCertificateAuthority.CanIssue(authority.GetAuthority(), certificateRequest, timeProvider.GetUtcNow()))
        {
            logger?.RequestRefused();
            return ControlRoomIssuance.Refused(2);
        }

        var identity = await enrollments.Claim(enrollmentId, secret, cancellationToken);
        if (string.IsNullOrEmpty(identity))
        {
            logger?.CodeRefused();
            return ControlRoomIssuance.Refused(1);
        }

        var issuance = await Issue(certificateRequest, identity, cancellationToken);
        logger?.Redeemed(identity);
        return issuance;
    }

    /// <summary>
    /// Renews a certificate for the same identity.
    /// </summary>
    /// <param name="current">The certificate the environment presented.</param>
    /// <param name="certificateRequest">The PKCS#10 certificate request, with a new key.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomIssuance"/>.</returns>
    public async Task<ControlRoomIssuance> Renew(X509Certificate2? current, byte[] certificateRequest, CancellationToken cancellationToken)
    {
        var root = authority.GetAuthority();
        if (current is null || !ControlRoomChain.ChainsTo(current, root, timeProvider.GetUtcNow(), ControlRoomChain.ClientAuthentication))
        {
            return ControlRoomIssuance.Refused(1);
        }

        // A revoked enrollment is not renewed, and neither is a certificate from before it was revoked: the tunnel refuses both, and so does this.
        var identity = ControlRoomChain.GetIdentity(current);
        if (identity is null || await authority.ResolveCertificate(current, cancellationToken) is null)
        {
            return ControlRoomIssuance.Refused(1);
        }

        return ControlRoomCertificateAuthority.CanIssue(root, certificateRequest, timeProvider.GetUtcNow()) ? await Issue(certificateRequest, identity, cancellationToken) : ControlRoomIssuance.Refused(2);
    }

    async Task<ControlRoomIssuance> Issue(byte[] certificateRequest, string identity, CancellationToken cancellationToken)
    {
        var root = authority.GetAuthority();
        var now = timeProvider.GetUtcNow();
        var notAfter = now + options.CertificateLifetime;
        var authorityExpires = new DateTimeOffset(root.NotAfter);
        if (notAfter > authorityExpires)
        {
            notAfter = authorityExpires;
        }

        // A certificate cannot start before the authority that signs it.
        var notBefore = now - _clockSkew;
        var authorityStarts = new DateTimeOffset(root.NotBefore);
        if (notBefore < authorityStarts)
        {
            notBefore = authorityStarts;
        }

        using var certificate = ControlRoomCertificateAuthority.IssueClient(root, certificateRequest, identity, notBefore, notAfter);

        // Recorded before it is handed out.
        await enrollments.Issued(identity, certificate.SerialNumber, new DateTimeOffset(certificate.NotAfter), cancellationToken);
        return new(
            0,
            Convert.ToBase64String(certificate.RawData),
            Convert.ToBase64String(root.RawData),
            identity,
            certificate.SerialNumber,
            new DateTimeOffset(certificate.NotAfter),
            options.Endpoint);
    }
}
