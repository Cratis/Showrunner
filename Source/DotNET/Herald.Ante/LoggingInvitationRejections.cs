// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Ante;

/// <summary>
/// The default <see cref="IInvitationRejections"/>: a rejection is a warning in the log, which the application replaces to act on it.
/// </summary>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public partial class LoggingInvitationRejections(ILogger<LoggingInvitationRejections> logger) : IInvitationRejections
{
    /// <inheritdoc/>
    public Task Rejected(EventSourceId invitation, InvitationRejectionReason reason, EventContext context)
    {
        InvitationWasRejected(logger, invitation.Value, reason);
        return Task.CompletedTask;
    }

    [LoggerMessage(LogLevel.Warning, "Ante rejected invitation {Invitation}: {Reason}")]
    static partial void InvitationWasRejected(ILogger logger, string invitation, InvitationRejectionReason reason);
}
