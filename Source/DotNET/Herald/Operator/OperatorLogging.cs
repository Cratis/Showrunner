// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Log messages for the operator side of Herald. None carries a recipient, a value or a credential.
/// </summary>
internal static partial class OperatorLogging
{
    [LoggerMessage(LogLevel.Information, "Herald declared {Kinds} email kind(s) to the operator")]
    internal static partial void Declared(this ILogger<OperatorDeclaration> logger, int kinds);

    [LoggerMessage(LogLevel.Information, "Herald refused {Subject} {RequestId} from the operator: {Reason}")]
    internal static partial void Refused(this ILogger<OperatorInbox> logger, string subject, string requestId, string reason);

    [LoggerMessage(LogLevel.Information, "Herald queued the email the operator requested as {RequestId}")]
    internal static partial void Queued(this ILogger<OperatorInbox> logger, string requestId);

    [LoggerMessage(LogLevel.Information, "Herald already queued the email the operator requested as {RequestId}")]
    internal static partial void AlreadyQueued(this ILogger<OperatorInbox> logger, string requestId);

    [LoggerMessage(LogLevel.Error, "A round of Herald's operator work failed with {ExceptionType}; the next round tries again")]
    internal static partial void RoundFailed(this ILogger<OperatorWorker> logger, string exceptionType);
}
