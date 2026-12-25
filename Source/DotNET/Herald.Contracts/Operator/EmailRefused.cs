// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Published by a product to tell its operator that it refused something the operator sent: a template that does not follow the
/// kind's rules, or a request for a kind it does not send. The previous template stays in force and nothing is sent.
/// </summary>
/// <param name="RequestId">The id of the request that was refused.</param>
/// <param name="Subject">What was refused: <c>template</c>, <c>look</c>, <c>sender</c> or <c>request</c>.</param>
/// <param name="Kind">The kind of email it concerned; empty when it concerned none.</param>
/// <param name="Reason">Why it was refused.</param>
[EventType]
[Public]
[Audience]
public record EmailRefused(string RequestId, string Subject, string Kind, string Reason);
