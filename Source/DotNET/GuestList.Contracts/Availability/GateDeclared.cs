// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model gates a part it did not gate when it last reported.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Target">The part of the model the gate guards, such as <c>Onboarding/Vessels/AddVessel</c>.</param>
/// <param name="Alternatives">The ways the gate opens, in a fixed order. Any one of them opens it.</param>
[EventType]
[Public]
[Audience]
public record GateDeclared(Product Product, EnvironmentName Environment, string Target, IEnumerable<AvailabilityAlternative> Alternatives);
