// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when the application no longer has a command it reported, or has a part of another kind at its
/// path.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Path">The path of the command.</param>
[EventType]
[Public]
[Audience]
public record CommandNoLongerDeclared(Product Product, EnvironmentName Environment, PartPath Path);
