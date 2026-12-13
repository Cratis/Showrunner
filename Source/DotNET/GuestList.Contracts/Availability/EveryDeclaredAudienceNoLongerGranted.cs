// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its environment stops granting every declared audience to everyone, so the operator's
/// decisions count again.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
[EventType]
[Public]
[Audience]
public record EveryDeclaredAudienceNoLongerGranted(Product Product, EnvironmentName Environment);
