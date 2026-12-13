// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model no longer gates a part it gated before.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Target">The part of the model the gate guarded.</param>
[EventType]
[Public]
[Audience]
public record GateNoLongerDeclared(Product Product, EnvironmentName Environment, string Target);
