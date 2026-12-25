// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Published by a product to tell its operator that the application reported an email as bounced.
/// </summary>
/// <param name="EmailId">The email.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Reason">Why it bounced.</param>
/// <param name="RequestId">The request the operator made; empty when the product sent it on its own.</param>
[EventType]
[Public]
[Audience]
public record EmailDeliveryReportedBounced(Guid EmailId, string Kind, string Reason, string RequestId);
