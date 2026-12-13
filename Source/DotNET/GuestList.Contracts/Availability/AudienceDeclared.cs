// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model declares an audience it did not declare when it last reported. The operator
/// uses it to know what can be granted.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the audience.</param>
/// <param name="Description">What the audience is; empty when the model does not say.</param>
/// <param name="Source">Where in the model it is declared; empty when unknown.</param>
[EventType]
[Public]
[Audience]
public record AudienceDeclared(Product Product, EnvironmentName Environment, AudienceName Name, string Description, string Source);
