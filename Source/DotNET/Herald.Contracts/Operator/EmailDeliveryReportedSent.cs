// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Published by a product to tell its operator that the mail server accepted an email that came from, or concerns, the operator.
/// It holds no recipient and no value.
/// </summary>
/// <param name="EmailId">The email.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language it was written in.</param>
/// <param name="Attempts">How many deliveries it took.</param>
/// <param name="RequestId">The request the operator made; empty when the product sent it on its own.</param>
[EventType]
[Public]
[Audience]
public record EmailDeliveryReportedSent(Guid EmailId, string Kind, string Language, int Attempts, string RequestId);
