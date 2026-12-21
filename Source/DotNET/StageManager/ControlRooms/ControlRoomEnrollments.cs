// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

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
        var held = await Read(controlRoom, cancellationToken);
        if (held is { } current)
        {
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

        var credentials = await client.Redeem(code, cancellationToken);
        if (credentials is null)
        {
            logger.RedemptionFailed(@namespace, controlRoom.Metadata.Name);
            return new(null, "RedemptionFailed", "The authority could not be reached or did not accept the code. A code works once.");
        }

        await Store(controlRoom, credentials, now, cancellationToken);

        // The code is spent. It is removed so that it is not kept where it could be read, and a new one is needed to enroll again.
        await cluster.WriteSecret(@namespace, controlRoom.Spec.EnrollmentSecretName, new Dictionary<string, string> { [ControlRoomSecretKeys.Redeemed] = credentials.Serial }, null, cancellationToken);
        logger.Redeemed(@namespace, controlRoom.Metadata.Name, credentials.Identity);
        return new(credentials, string.Empty, string.Empty);
    }

    Task Store(ControlRoom controlRoom, ControlRoomCredentials credentials, DateTimeOffset issuedAt, CancellationToken cancellationToken) =>
        cluster.WriteSecret(
            controlRoom.Metadata.NamespaceProperty,
            ControlRoomNames.CertificateSecret(controlRoom),
            new Dictionary<string, string>
            {
                [ControlRoomSecretKeys.Certificate] = credentials.CertificatePem,
                [ControlRoomSecretKeys.PrivateKey] = credentials.PrivateKeyPem,
                [ControlRoomSecretKeys.Authority] = credentials.AuthorityPem,
                [ControlRoomSecretKeys.Identity] = credentials.Identity,
                [ControlRoomSecretKeys.Serial] = credentials.Serial,
                [ControlRoomSecretKeys.Endpoint] = credentials.Endpoint,
                [ControlRoomSecretKeys.IssuedAt] = issuedAt.ToString("O", CultureInfo.InvariantCulture),
                [ControlRoomSecretKeys.NotAfter] = credentials.NotAfter.ToString("O", CultureInfo.InvariantCulture)
            },
            controlRoom,
            cancellationToken);
}
