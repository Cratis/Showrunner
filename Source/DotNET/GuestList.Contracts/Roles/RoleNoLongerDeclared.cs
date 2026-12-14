// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Contracts.Roles;

/// <summary>
/// A product reports that it no longer declares a role in the environment.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the product reports from.</param>
/// <param name="Name">The name of the role.</param>
[EventType]
[Public]
[Audience]
public record RoleNoLongerDeclared(Product Product, EnvironmentName Environment, RoleName Name);
