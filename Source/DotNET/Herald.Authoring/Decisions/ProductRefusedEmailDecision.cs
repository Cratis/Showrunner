// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Decisions;

/// <summary>
/// Recorded when a product refused something the operator sent. It is the operator side's own record of the public
/// <c>EmailRefused</c> the product published.
/// </summary>
/// <param name="RequestId">The id of the decision or request that was refused.</param>
/// <param name="Subject">What was refused: <c>template</c>, <c>look</c>, <c>sender</c> or <c>request</c>.</param>
/// <param name="Kind">The kind of email it concerned; empty when it concerned none.</param>
/// <param name="Reason">Why it was refused.</param>
[EventType]
public record ProductRefusedEmailDecision(string RequestId, string Subject, string Kind, string Reason);
