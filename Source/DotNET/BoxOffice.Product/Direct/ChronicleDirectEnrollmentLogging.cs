// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

internal static partial class ChronicleDirectEnrollmentLogging
{
    [LoggerMessage(LogLevel.Warning, "The Chronicle kernel could not be told to dial Cratis Direct ({ExceptionType}); it connects only when it is configured with Federation:Dial")]
    internal static partial void KernelCouldNotBeToldToDial(this ILogger<ChronicleDirectEnrollment> logger, string exceptionType);

    [LoggerMessage(LogLevel.Information, "The Chronicle kernel did not take the pasted code as a replacement ({ExceptionType}); it keeps the enrollment it holds")]
    internal static partial void ReplacementNotAccepted(this ILogger<ChronicleDirectEnrollment> logger, string exceptionType);

    [LoggerMessage(LogLevel.Information, "The Chronicle kernel is enrolled already; going on with the enrollment it holds")]
    internal static partial void AlreadyEnrolled(this ILogger<ChronicleDirectEnrollment> logger);

    [LoggerMessage(LogLevel.Warning, "The endpoint the enrollment code carries cannot be read, so it cannot be checked against the pinned host or the typed endpoint")]
    internal static partial void EndpointNotReadable(this ILogger<ChronicleDirectEnrollment> logger);

    [LoggerMessage(LogLevel.Warning, "The kernel enrolled with an endpoint that is not on the pinned host")]
    internal static partial void EndpointNotAllowedAfterRedeeming(this ILogger<ChronicleDirectEnrollment> logger);

    [LoggerMessage(LogLevel.Warning, "Chronicle refused to redeem the enrollment code ({ExceptionType}). The kernel said: {Reason}. If that names authorization, the application's principal must be an administrator or listed in Federation:Enrollment:Applications")]
    internal static partial void RedemptionRefused(this ILogger<ChronicleDirectEnrollment> logger, string exceptionType, string reason);

    [LoggerMessage(LogLevel.Warning, "Chronicle could not be reached to redeem the enrollment code: {ExceptionType}")]
    internal static partial void RedemptionNotReachable(this ILogger<ChronicleDirectEnrollment> logger, string exceptionType);

    [LoggerMessage(LogLevel.Warning, "The enrollment status of the Chronicle kernel could not be read: {ExceptionType}")]
    internal static partial void StatusNotAvailable(this ILogger<ChronicleDirectEnrollment> logger, string exceptionType);

    [LoggerMessage(LogLevel.Warning, "The Chronicle kernel no longer holds a usable certificate (enrolled: {Enrolled}, expired: {Expired})")]
    internal static partial void EnrollmentLost(this ILogger<ChronicleDirectEnrollment> logger, bool enrolled, bool expired);

    [LoggerMessage(LogLevel.Warning, "The authority refused the link of the Chronicle kernel, as it does when the enrollment was revoked; a new code is needed")]
    internal static partial void LinkDenied(this ILogger<ChronicleDirectEnrollment> logger);

    [LoggerMessage(LogLevel.Warning, "The Chronicle kernel is enrolled but has no successful exchange over the link. Reason from the kernel: {Reason}")]
    internal static partial void NotConnected(this ILogger<ChronicleDirectEnrollment> logger, string reason);
}
