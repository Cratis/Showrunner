// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Decisions;

/// <summary>
/// Recorded when an operator decided the look shared by every email of a product. The outbox publishes it as
/// <c>EmailLookSet</c>.
/// </summary>
/// <param name="Environment">The environment the look is for.</param>
/// <param name="BrandColor">The brand color, such as <c>#2563eb</c>.</param>
/// <param name="Footer">The footer.</param>
/// <param name="RequestId">The id of the decision, which a refusal by the product names.</param>
[EventType]
public record EmailLookDecided(string Environment, string BrandColor, string Footer, string RequestId);
