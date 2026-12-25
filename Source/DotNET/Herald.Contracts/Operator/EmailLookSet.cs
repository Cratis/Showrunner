// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Sent by an operator to set the look shared by every email of a product.
/// </summary>
/// <param name="Environment">The environment the look is for.</param>
/// <param name="BrandColor">The brand color, such as <c>#2563eb</c>.</param>
/// <param name="Footer">The footer.</param>
/// <param name="RequestId">The id of the request, which a refusal names.</param>
[EventType]
[Public]
[Audience]
public record EmailLookSet(string Environment, string BrandColor, string Footer, string RequestId);
