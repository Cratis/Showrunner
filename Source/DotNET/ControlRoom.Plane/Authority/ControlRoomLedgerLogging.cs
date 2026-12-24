// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// The log messages of <see cref="ControlRoomEnrollmentLedger"/>. They name the enrollment and the reason, never the secret.
/// </summary>
internal static partial class ControlRoomLedgerLogging
{
    [LoggerMessage(LogLevel.Warning, "The enrollment {EnrollmentId} was not claimed: it does not name an environment")]
    internal static partial void NotAnEnvironment(this ILogger<ControlRoomEnrollmentLedger> logger, string enrollmentId);

    [LoggerMessage(LogLevel.Warning, "The enrollment {EnrollmentId} was not claimed: no such enrollment was created for environment {Environment} ({Count} events of the kinds {Kinds} found there)")]
    internal static partial void NeverCreated(this ILogger<ControlRoomEnrollmentLedger> logger, string enrollmentId, string environment, int count, string kinds);

    [LoggerMessage(LogLevel.Warning, "The enrollment {EnrollmentId} was not claimed: spent {Spent}, revoked after it was made {Revoked}, expired {Expired}, secret matches {SecretMatches}")]
    internal static partial void NotClaimable(this ILogger<ControlRoomEnrollmentLedger> logger, string enrollmentId, bool spent, bool revoked, bool expired, bool secretMatches);

    [LoggerMessage(LogLevel.Warning, "The enrollment {EnrollmentId} was not claimed: the redemption could not be appended. Constraints: {Constraints}. Errors: {Errors}")]
    internal static partial void NotAppended(this ILogger<ControlRoomEnrollmentLedger> logger, string enrollmentId, string constraints, string errors);
}
