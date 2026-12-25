// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Compliance.GDPR;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Sent by an operator to ask the product to send an email through its own Herald. The product sends it only when it has
/// allowed the kind, and sends it once whatever the number of deliveries of the request.
/// </summary>
/// <remarks>
/// The recipient and the values are personal data, protected under the compliance subject of the event. The subject names
/// the person the email is for.
/// </remarks>
/// <param name="RequestId">The id of the request, unique for each email the operator wants sent.</param>
/// <param name="Environment">The environment the email is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Recipient">The address the email is for.</param>
/// <param name="RecipientName">The name of the recipient; empty for none.</param>
/// <param name="Language">The language to write in; empty for the product's default.</param>
/// <param name="Values">The values of the email, by the names its kind declares.</param>
[EventType]
[Public]
[Audience]
public record EmailRequested(
    string RequestId,
    string Environment,
    string Kind,
    [property: PII] string Recipient,
    [property: PII] string RecipientName,
    string Language,
    [property: PII] IReadOnlyDictionary<string, string> Values);
