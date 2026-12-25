// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// What became of one email of a product.
/// </summary>
/// <param name="EmailId">The email.</param>
/// <param name="Outcome">What became of it: <c>sent</c>, <c>failed</c> or <c>bounced</c>.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language it was written in; empty for a bounce.</param>
/// <param name="Attempts">How many deliveries were tried; zero for a bounce.</param>
/// <param name="Reason">Why it failed or bounced; empty when it was sent.</param>
/// <param name="RequestId">The request the operator made; empty when the product sent it on its own.</param>
/// <param name="Reported">When the product reported it.</param>
public record EmailOutcome(Guid EmailId, string Outcome, string Kind, string Language, int Attempts, string Reason, string RequestId, DateTimeOffset Reported);
