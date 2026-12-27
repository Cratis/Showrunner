// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Contracts.Roles;

/// <summary>
/// A product reports which of its roles belong to the organization that owns the solution, such as its support staff: the whole set,
/// whenever it differs from the one reported before. The roles themselves are reported by <see cref="RoleDeclared"/> and
/// <see cref="RoleChanged"/>; this says which of them are system owner roles.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the product reports from.</param>
/// <param name="Roles">The system owner roles in ordinal order, none when the product has none any more.</param>
[EventType]
[Public]
[Audience]
public record SystemOwnerRolesChanged(Product Product, EnvironmentName Environment, IEnumerable<RoleName> Roles);
