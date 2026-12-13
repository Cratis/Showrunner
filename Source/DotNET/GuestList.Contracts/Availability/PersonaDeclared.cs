// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model declares a persona it did not declare when it last reported.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the persona.</param>
/// <param name="Audiences">The audiences the model gives the persona, in ordinal order.</param>
[EventType]
[Public]
[Audience]
public record PersonaDeclared(Product Product, EnvironmentName Environment, string Name, IEnumerable<AudienceName> Audiences);
