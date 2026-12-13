// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model says something else about an availability block it declared before, or opens
/// it in other ways.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the block.</param>
/// <param name="Description">What the block is for; empty when the model does not say.</param>
/// <param name="Source">Where in the model it is declared; empty when unknown.</param>
/// <param name="Alternatives">The ways the block opens, in a fixed order. Any one of them opens it.</param>
[EventType]
[Public]
[Audience]
public record AvailabilityBlockChanged(Product Product, EnvironmentName Environment, string Name, string Description, string Source, IEnumerable<AvailabilityAlternative> Alternatives);
