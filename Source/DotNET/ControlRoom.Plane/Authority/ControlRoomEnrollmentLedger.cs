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
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>, when the host gives one.</param>
public class ControlRoomEnrollmentLedger(IControlRoomEventStores eventStores, TimeProvider timeProvider, ILogger<ControlRoomEnrollmentLedger>? logger = null) : IControlRoomEnrollments
{
    /// <inheritdoc/>
    public async Task<string?> Claim(string enrollmentId, string secret, CancellationToken cancellationToken)
    {
        var environment = ControlRoomEnvironmentIds.EnvironmentOf(enrollmentId);
        if (environment is null)
        {
            logger?.NotAnEnvironment(enrollmentId);
            return null;
        }

        var eventStore = await eventStores.Get();
        var eventTypes = new[] { typeof(ControlRoomEnrollmentCreated), typeof(ControlRoomEnrollmentRedeemed), typeof(ControlRoomEnvironmentRevoked) }.Select(eventStore.EventTypes.GetEventTypeFor).ToArray();
        var events = (await eventStore.EventLog.GetForEventSourceIdAndEventTypes(new EventSourceId(environment), eventTypes)).Select(_ => _.Content).ToArray();

        var createdAt = Array.FindLastIndex(events, _ => _ is ControlRoomEnrollmentCreated created && created.EnrollmentId == enrollmentId);
        if (createdAt < 0 || events[createdAt] is not ControlRoomEnrollmentCreated enrollment)
        {
            logger?.NeverCreated(enrollmentId, environment, events.Length, string.Join(", ", events.Select(_ => _.GetType().Name).Distinct()));
            return null;
        }

        var spent = events.OfType<ControlRoomEnrollmentRedeemed>().Any(_ => _.EnrollmentId == enrollmentId);
        var revokedAfter = events.Skip(createdAt + 1).Any(_ => _ is ControlRoomEnvironmentRevoked);

        // Only the newest code of an environment can be redeemed: a later code replaces this one, and so does the redemption of any other,
        // so a code that leaked or was left behind cannot enroll a second holder of the same identity.
        var superseded = events.Skip(createdAt + 1).Any(_ => _ is ControlRoomEnrollmentCreated or ControlRoomEnrollmentRedeemed);
        var expired = enrollment.ExpiresAt <= timeProvider.GetUtcNow();
        var matches = ControlRoomSecrets.Matches(secret, enrollment.SecretHash);
        if (spent || revokedAfter || superseded || expired || !matches)
        {
            logger?.NotClaimable(enrollmentId, spent, revokedAfter || superseded, expired, matches);
            return null;
        }

        var result = await eventStore.EventLog.AppendOnce(
            new EventSourceId(environment),
            new ControlRoomEnrollmentRedeemed(enrollmentId),
            new IdempotencyKey("controlroom-redeemed-" + enrollmentId));

        if (!result.IsSuccess)
        {
            logger?.NotAppended(enrollmentId, string.Join("; ", result.ConstraintViolations.Select(_ => _.Message)), string.Join("; ", result.Errors));
        }

        // An append under a key that was already used is answered as done already, not as a failure, so two callers racing with the same code
        // would both look successful: only the one whose append was the first holds the code.
        return result.IsSuccess && !result.WasAlreadyAppended ? environment : null;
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
