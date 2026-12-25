// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// Something a product refused.
/// </summary>
/// <param name="RequestId">The id of the decision or request that was refused.</param>
/// <param name="Subject">What was refused: <c>template</c>, <c>look</c>, <c>sender</c> or <c>request</c>.</param>
/// <param name="Kind">The kind of email it concerned; empty when it concerned none.</param>
/// <param name="Reason">Why it was refused.</param>
/// <param name="Refused">When the product reported it.</param>
public record EmailRefusal(string RequestId, string Subject, string Kind, string Reason, DateTimeOffset Refused);
