// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Compliance.GDPR;

namespace Cratis.Showrunner.Herald.Authoring.Decisions;

/// <summary>
/// Recorded when an operator decided to ask a product to send an email. The outbox publishes it as <c>EmailRequested</c>.
/// </summary>
/// <remarks>
/// The recipient and the values are personal data and are protected where they are recorded, as they are in the public event.
/// </remarks>
/// <param name="RequestId">The id of the request, unique for each email.</param>
/// <param name="Environment">The environment the email is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Recipient">The address the email is for.</param>
/// <param name="RecipientName">The name of the recipient; empty for none.</param>
/// <param name="Language">The language to write in; empty for the product's default.</param>
/// <param name="Values">The values of the email, by the names its kind declares.</param>
[EventType]
public record EmailRequestDecided(
    string RequestId,
    string Environment,
    string Kind,
    [property: PII] string Recipient,
    [property: PII] string RecipientName,
    string Language,
    [property: PII] IReadOnlyDictionary<string, string> Values);
