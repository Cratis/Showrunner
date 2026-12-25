// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Ante;

/// <summary>
/// Defines what the application does when Ante rejects an invitation, such as telling the person who sent it.
/// </summary>
public interface IInvitationRejections
{
    /// <summary>
    /// Called once for each rejection Ante published.
    /// </summary>
    /// <param name="invitation">The event source id of the invitation that was rejected.</param>
    /// <param name="reason">Why Ante rejected it.</param>
    /// <param name="context">The <see cref="EventContext"/> of the rejection.</param>
    /// <returns>A task that completes when the application has acted on it.</returns>
    Task Rejected(EventSourceId invitation, InvitationRejectionReason reason, EventContext context);
}
