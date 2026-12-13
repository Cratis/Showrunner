// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model no longer declares an audience it declared before. A grant of the audience is
/// kept, but it no longer matches a gate.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the audience.</param>
[EventType]
[Public]
[Audience]
public record AudienceNoLongerDeclared(Product Product, EnvironmentName Environment, AudienceName Name);
