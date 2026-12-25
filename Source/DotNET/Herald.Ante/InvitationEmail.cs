// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Cratis.Showrunner.Herald.Contracts.Emails;

namespace Cratis.Showrunner.Herald.Ante;

/// <summary>
/// Builds the email request for an invitation token, from the one event and the options.
/// </summary>
public static class InvitationEmail
{
    /// <summary>
    /// Builds the request to send for a token Ante issued.
    /// </summary>
    /// <param name="issued">The <see cref="InvitationTokenIssued"/>.</param>
    /// <param name="invitation">The event source id of the invitation.</param>
    /// <param name="options">The <see cref="HeraldAnteOptions"/>.</param>
    /// <returns>The <see cref="EmailRequest"/>, or null when the token does not carry an address to send it to.</returns>
    public static EmailRequest? For(InvitationTokenIssued issued, EventSourceId invitation, HeraldAnteOptions options)
    {
        if (issued.Email is null || string.IsNullOrWhiteSpace(issued.Email.Value))
        {
            return null;
        }

        var values = new Dictionary<string, string>
        {
            [options.LinkValue] = $"{options.PublicBaseAddress.TrimEnd('/')}/invite/{issued.Token}"
        };
        Add(values, options.OrganizationValue, issued.TenantName?.Value);
        Add(values, options.InviteeValue, issued.InviteeName?.Value);
        Add(values, options.InviterValue, issued.InviterName?.Value);
        Add(values, options.MessageValue, issued.Message?.Value);
        if (issued.ExpiresAt != DateTimeOffset.UnixEpoch)
        {
            values[options.ExpiresValue] = issued.ExpiresAt.ToString("O", CultureInfo.InvariantCulture);
        }

        return new EmailRequest(
            new EmailKind(issued.FlowType == InvitationFlowType.CreateTenant ? options.CreateKind : options.JoinKind),
            invitation,
            issued.Email.Value,
            values)
        {
            ToName = issued.InviteeName?.Value ?? string.Empty,
            Language = string.IsNullOrWhiteSpace(issued.Language) ? null : new EmailLanguage(issued.Language),
            IdempotencyKey = KeyFor(invitation, issued.Token)
        };
    }

    /// <summary>
    /// Gets the key that makes an email happen once per token: a reissue signs a new token, so it is a new email, and a
    /// redelivery or a replay of the same token is not. The key holds a digest of the token, never the token.
    /// </summary>
    /// <param name="invitation">The event source id of the invitation.</param>
    /// <param name="token">The signed token.</param>
    /// <returns>The key.</returns>
    public static string KeyFor(EventSourceId invitation, string token) =>
        $"invitation-email:{invitation.Value}:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)))[..32]}";

    static void Add(Dictionary<string, string> values, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values[name] = value;
        }
    }
}
