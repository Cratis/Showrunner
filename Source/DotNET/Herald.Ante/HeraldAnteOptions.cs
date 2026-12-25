// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Ante;

/// <summary>
/// Represents the options for sending the invitation emails of Ante's invitations.
/// </summary>
public class HeraldAnteOptions
{
    /// <summary>
    /// Gets or sets the public address the invitation link starts with, which is the origin of the proxy that handles
    /// <c>/invite/{token}</c>, such as <c>https://app.example.com</c>, with any deployment prefix. It must be set.
    /// </summary>
    public string PublicBaseAddress { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the kind of email sent for an invitation to join an organization.
    /// </summary>
    public string JoinKind { get; set; } = "invitation-to-join";

    /// <summary>
    /// Gets or sets the kind of email sent for an invitation to create an organization.
    /// </summary>
    public string CreateKind { get; set; } = "invitation-to-create";

    /// <summary>
    /// Gets or sets the name of the value that holds the invitation link in the templates.
    /// </summary>
    public string LinkValue { get; set; } = "invitation.link";

    /// <summary>
    /// Gets or sets the name of the value that holds the name of the organization the person is invited to join, which a
    /// template for the create flow does not receive.
    /// </summary>
    public string OrganizationValue { get; set; } = "organization.name";

    /// <summary>
    /// Gets or sets the name of the value that holds the name of the invited person.
    /// </summary>
    public string InviteeValue { get; set; } = "invitee.name";

    /// <summary>
    /// Gets or sets the name of the value that holds the name of the person who invited them.
    /// </summary>
    public string InviterValue { get; set; } = "inviter.name";

    /// <summary>
    /// Gets or sets the name of the value that holds the inviter's personal message.
    /// </summary>
    public string MessageValue { get; set; } = "invitation.message";

    /// <summary>
    /// Gets or sets the name of the value that holds when the link expires, as an ISO 8601 date and time. It is not given
    /// when Ante does not know the expiry.
    /// </summary>
    public string ExpiresValue { get; set; } = "invitation.expires";
}
