// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Globalization;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Gives a control room its certificate: redeems the enrollment code once, keeps the certificate and key in a Secret in the environment, and renews
/// it once half of its life has passed. The key is made here and never leaves the environment.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="client">The <see cref="ControlRoomEnrollmentClient"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomEnrollments(IControlRoomCluster cluster, ControlRoomEnrollmentClient client, TimeProvider timeProvider, ILogger<ControlRoomEnrollments> logger)
{
    readonly ConcurrentDictionary<string, ControlRoomCredentials> _unsaved = new(StringComparer.Ordinal);
    readonly ConcurrentDictionary<string, string> _enrollmentOf = new(StringComparer.Ordinal);

    /// <summary>
    /// Reads the credentials a control room holds, without asking the authority for anything.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The credentials and when they were issued, or null when there are none.</returns>
    public async Task<(ControlRoomCredentials Credentials, DateTimeOffset IssuedAt)?> Read(ControlRoom controlRoom, CancellationToken cancellationToken)
    {
        var @namespace = controlRoom.Metadata.NamespaceProperty;
        var name = ControlRoomNames.CertificateSecret(controlRoom);
        var certificate = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.Certificate, cancellationToken);
        var key = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.PrivateKey, cancellationToken);
        var authority = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.Authority, cancellationToken);
        var identity = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.Identity, cancellationToken);
        var serial = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.Serial, cancellationToken);
        var endpoint = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.Endpoint, cancellationToken);
        var notAfter = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.NotAfter, cancellationToken);
        var issuedAt = await cluster.GetSecretValue(@namespace, name, ControlRoomSecretKeys.IssuedAt, cancellationToken);
        if (certificate is null || key is null || authority is null || identity is null || serial is null || endpoint is null
            || !DateTimeOffset.TryParse(notAfter, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expires)
            || !DateTimeOffset.TryParse(issuedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var issued))
        {
            return null;
        }

        return (new(certificate, key, authority, identity, serial, expires, endpoint), issued);
    }

    /// <summary>
    /// Makes sure a control room holds a valid certificate.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomEnrollmentState"/>.</returns>
    public async Task<ControlRoomEnrollmentState> Ensure(ControlRoom controlRoom, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        // A redemption that succeeded but could not be written down is finished first: the code is spent, and these are the only credentials there are.
        var key = controlRoom.Metadata.NamespaceProperty + "/" + controlRoom.Metadata.Name;
        if (_unsaved.TryGetValue(key, out var unsaved))
        {
            await Store(controlRoom, unsaved, now, cancellationToken);
            _unsaved.TryRemove(key, out _);
        }

        var held = await Read(controlRoom, cancellationToken);
        if (held is { } current)
        {
            // A code beside a certificate is either the one the certificate came from, which is spent and removed, or a new one a person put there to
            // enroll again, after a revocation or an expiry. The new one replaces what is held; when it is not accepted, what is held stays.
            if (await NewCode(controlRoom, current.Credentials, now, cancellationToken) is { } code)
            {
                var replaced = await Redeem(controlRoom, code, now, cancellationToken);
                if (replaced.Enrolled)
                {
                    return replaced;
                }
            }
            else
            {
                await RemoveSpentCode(controlRoom, current.Credentials, cancellationToken);
            }

            if (current.Credentials.NotAfter <= now)
            {
                return new(null, "CertificateExpired", "The certificate has expired. Enroll again with a new code.");
            }

            var dueAt = current.IssuedAt + ((current.Credentials.NotAfter - current.IssuedAt) / 2);
            if (now < dueAt)
            {
                return new(current.Credentials, string.Empty, string.Empty);
            }

            var renewed = await client.Renew(current.Credentials, cancellationToken);
            if (renewed is null)
            {
                logger.RenewalFailed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name);
                return new(current.Credentials, string.Empty, string.Empty);
            }

            await Store(controlRoom, renewed, now, cancellationToken);
            logger.Renewed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name);
            return new(renewed, string.Empty, string.Empty);
        }

        return await Redeem(controlRoom, now, cancellationToken);
    }

    static bool IsFor(ControlRoomEnrollmentCode code, string? expected) =>
        string.IsNullOrWhiteSpace(expected)
        || (Uri.TryCreate(expected.Trim(), UriKind.Absolute, out var wanted)
            && Uri.TryCreate(code.Endpoint, UriKind.Absolute, out var carried)
            && wanted.Scheme == Uri.UriSchemeHttps
            && string.Equals(wanted.Authority, carried.Authority, StringComparison.OrdinalIgnoreCase));

    async Task<ControlRoomEnrollmentState> Redeem(ControlRoom controlRoom, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var @namespace = controlRoom.Metadata.NamespaceProperty;
        if (string.IsNullOrWhiteSpace(controlRoom.Spec.EnrollmentSecretName))
        {
            return new(null, "NoEnrollment", "The control room holds no certificate and names no enrollment Secret.");
        }

        var text = await cluster.GetSecretValue(@namespace, controlRoom.Spec.EnrollmentSecretName, ControlRoomSecretKeys.Code, cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new(null, "NoCode", "The enrollment Secret holds no code. Create an enrollment in the control plane and put its code in the Secret.");
        }

        if (!ControlRoomEnrollmentCode.TryParse(text, out var code))
        {
            return new(null, "InvalidCode", "The enrollment code could not be read.");
        }

        return await Redeem(controlRoom, code, now, cancellationToken);
    }

    async Task<ControlRoomEnrollmentCode?> NewCode(ControlRoom controlRoom, ControlRoomCredentials held, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var @namespace = controlRoom.Metadata.NamespaceProperty;
        if (string.IsNullOrWhiteSpace(controlRoom.Spec.EnrollmentSecretName)
            || !ControlRoomEnrollmentCode.TryParse(await cluster.GetSecretValue(@namespace, controlRoom.Spec.EnrollmentSecretName, ControlRoomSecretKeys.Code, cancellationToken), out var code))
        {
            return null;
        }

        // A certificate stored before the enrollment was written beside it cannot tell the two apart, so its code counts as spent until the certificate expires.
        var enrollment = await cluster.GetSecretValue(@namespace, ControlRoomNames.CertificateSecret(controlRoom), ControlRoomSecretKeys.Enrollment, cancellationToken);
        var isNew = string.IsNullOrEmpty(enrollment)
            ? held.NotAfter <= now
            : !string.Equals(enrollment, code.EnrollmentId, StringComparison.Ordinal);
        return isNew ? code : null;
    }

    async Task<ControlRoomEnrollmentState> Redeem(ControlRoom controlRoom, ControlRoomEnrollmentCode code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var @namespace = controlRoom.Metadata.NamespaceProperty;

        // Whoever put the code there may have said which control plane it is expected to be for; so may the resource. A code that names another is not redeemed:
        // the code decides which authority this environment will trust and obey.
        var expected = await cluster.GetSecretValue(@namespace, controlRoom.Spec.EnrollmentSecretName, ControlRoomSecretKeys.Tunnel, cancellationToken);
        if (!IsFor(code, expected) || !IsFor(code, controlRoom.Spec.Endpoint))
        {
            return new(null, "UnexpectedAuthority", "The enrollment code is for another control plane than the one this control room is declared for, so it was not redeemed.");
        }

        var credentials = await client.Redeem(code, cancellationToken);
        if (credentials is null)
        {
            logger.RedemptionFailed(@namespace, controlRoom.Metadata.Name, client.LastFailure);
            return new(null, "RedemptionFailed", "The authority could not be reached or did not accept the code. A code works once.");
        }

        var key = @namespace + "/" + controlRoom.Metadata.Name;
        _unsaved[key] = credentials;
        _enrollmentOf[credentials.Serial] = code.EnrollmentId;
        await Store(controlRoom, credentials, now, cancellationToken);
        _unsaved.TryRemove(key, out _);
        logger.Redeemed(@namespace, controlRoom.Metadata.Name, credentials.Identity);

        // Done on its own, so a failure here is tried again on the next reconcile and does not lose what was stored.
        await RemoveSpentCode(controlRoom, credentials, cancellationToken);
        return new(credentials, string.Empty, string.Empty);
    }

    async Task RemoveSpentCode(ControlRoom controlRoom, ControlRoomCredentials credentials, CancellationToken cancellationToken)
    {
        var name = controlRoom.Spec.EnrollmentSecretName;
        if (string.IsNullOrWhiteSpace(name) || await cluster.GetSecretValue(controlRoom.Metadata.NamespaceProperty, name, ControlRoomSecretKeys.Code, cancellationToken) is null)
        {
            return;
        }

        // The code is spent. It is removed so that it is not kept where it could be read, and a new one is needed to enroll again. Only the code is
        // taken out: whatever else the Secret holds is not this operator's to remove.
        await cluster.RemoveSecretKey(controlRoom.Metadata.NamespaceProperty, name, ControlRoomSecretKeys.Code, new Dictionary<string, string> { [ControlRoomSecretKeys.Redeemed] = credentials.Serial }, cancellationToken);
    }

    async Task Store(ControlRoom controlRoom, ControlRoomCredentials credentials, DateTimeOffset issuedAt, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>
        {
            [ControlRoomSecretKeys.Certificate] = credentials.CertificatePem,
            [ControlRoomSecretKeys.PrivateKey] = credentials.PrivateKeyPem,
            [ControlRoomSecretKeys.Authority] = credentials.AuthorityPem,
            [ControlRoomSecretKeys.Identity] = credentials.Identity,
            [ControlRoomSecretKeys.Serial] = credentials.Serial,
            [ControlRoomSecretKeys.Endpoint] = credentials.Endpoint,
            [ControlRoomSecretKeys.IssuedAt] = issuedAt.ToString("O", CultureInfo.InvariantCulture),
            [ControlRoomSecretKeys.NotAfter] = credentials.NotAfter.ToString("O", CultureInfo.InvariantCulture)
        };

        // A renewed certificate comes from the same enrollment as the one it replaces.
        var enrollment = _enrollmentOf.TryGetValue(credentials.Serial, out var redeemed)
            ? redeemed
            : await cluster.GetSecretValue(controlRoom.Metadata.NamespaceProperty, ControlRoomNames.CertificateSecret(controlRoom), ControlRoomSecretKeys.Enrollment, cancellationToken);
        if (!string.IsNullOrEmpty(enrollment))
        {
            values[ControlRoomSecretKeys.Enrollment] = enrollment;
        }

        await cluster.WriteSecret(controlRoom.Metadata.NamespaceProperty, ControlRoomNames.CertificateSecret(controlRoom), values, controlRoom, cancellationToken);
        _enrollmentOf.TryRemove(credentials.Serial, out _);
    }
}
