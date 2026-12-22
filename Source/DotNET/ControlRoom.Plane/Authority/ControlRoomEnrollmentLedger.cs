// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// The enrollments of environments, kept as events: a code is single use because the fact that it was redeemed is appended under a key that only one
/// caller can append.
/// </summary>
/// <param name="eventStores">Where the environments are recorded.</param>
/// <param name="timeProvider">The clock.</param>
public class ControlRoomEnrollmentLedger(IControlRoomEventStores eventStores, TimeProvider timeProvider) : IControlRoomEnrollments
{
    /// <inheritdoc/>
    public async Task<string?> Claim(string enrollmentId, string secret, CancellationToken cancellationToken)
    {
        var environment = ControlRoomEnvironmentIds.EnvironmentOf(enrollmentId);
        if (environment is null)
        {
            return null;
        }

        var eventStore = await eventStores.Get();
        var eventTypes = new[] { typeof(ControlRoomEnrollmentCreated), typeof(ControlRoomEnrollmentRedeemed), typeof(ControlRoomEnvironmentRevoked) }.Select(eventStore.EventTypes.GetEventTypeFor).ToArray();
        var events = (await eventStore.EventLog.GetForEventSourceIdAndEventTypes(new EventSourceId(environment), eventTypes)).Select(_ => _.Content).ToArray();

        var createdAt = Array.FindLastIndex(events, _ => _ is ControlRoomEnrollmentCreated created && created.EnrollmentId == enrollmentId);
        if (createdAt < 0 || events[createdAt] is not ControlRoomEnrollmentCreated enrollment)
        {
            return null;
        }

        var spent = events.OfType<ControlRoomEnrollmentRedeemed>().Any(_ => _.EnrollmentId == enrollmentId);
        var revokedAfter = events.Skip(createdAt + 1).Any(_ => _ is ControlRoomEnvironmentRevoked);
        if (spent || revokedAfter || enrollment.ExpiresAt <= timeProvider.GetUtcNow() || !ControlRoomSecrets.Matches(secret, enrollment.SecretHash))
        {
            return null;
        }

        var result = await eventStore.EventLog.AppendOnce(
            new EventSourceId(environment),
            new ControlRoomEnrollmentRedeemed(enrollmentId),
            new IdempotencyKey("controlroom-redeemed-" + enrollmentId));

        return result.IsSuccess ? environment : null;
    }

    /// <inheritdoc/>
    public async Task Issued(string identity, string serial, DateTimeOffset notAfter, CancellationToken cancellationToken)
    {
        var eventStore = await eventStores.Get();
        var result = await eventStore.EventLog.Append(new EventSourceId(identity), new ControlRoomCertificateIssued(serial, notAfter));
        if (!result.IsSuccess)
        {
            throw new CryptographicException("The certificate was not recorded, so it is not handed out.");
        }
    }
}
