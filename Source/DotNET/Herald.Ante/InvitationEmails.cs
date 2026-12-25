// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Ante;

/// <summary>
/// Sends the invitation email for each token Ante issues, and passes Ante's rejections on to the application.
/// </summary>
/// <param name="emails">The <see cref="IEmails"/>.</param>
/// <param name="rejections">The <see cref="IInvitationRejections"/>.</param>
/// <param name="options">The <see cref="HeraldAnteOptions"/>.</param>
[Reactor(Id)]
public class InvitationEmails(IEmails emails, IInvitationRejections rejections, IOptions<HeraldAnteOptions> options) : IReactor
{
    /// <summary>
    /// The id of the reactor.
    /// </summary>
    public const string Id = "Cratis.Showrunner.Herald.Ante.InvitationEmails";

    /// <summary>
    /// Sends the email for a token. Handling the same token again, as a redelivery or a replay does, queues nothing more.
    /// </summary>
    /// <param name="issued">The <see cref="InvitationTokenIssued"/>.</param>
    /// <param name="context">The <see cref="EventContext"/>.</param>
    /// <returns>A task that completes when the email is queued.</returns>
    public async Task TokenIssued(InvitationTokenIssued issued, EventContext context)
    {
        var request = InvitationEmail.For(issued, context.EventSourceId, options.Value);
        if (request is not null)
        {
            await emails.Send(request);
        }
    }

    /// <summary>
    /// Passes a rejection on to the application.
    /// </summary>
    /// <param name="rejected">The <see cref="InvitationRejected"/>.</param>
    /// <param name="context">The <see cref="EventContext"/>.</param>
    /// <returns>A task that completes when the application has acted on it.</returns>
    public Task Rejected(InvitationRejected rejected, EventContext context) => rejections.Rejected(context.EventSourceId, rejected.Reason, context);
}
