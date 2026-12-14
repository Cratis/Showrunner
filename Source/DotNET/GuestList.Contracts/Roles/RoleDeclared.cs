// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Contracts.Roles;

/// <summary>
/// A product reports that a role is new: it did not declare it in the environment before.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the product reports from.</param>
/// <param name="Name">The name of the role.</param>
/// <param name="Description">What the role is for, or empty.</param>
/// <param name="Carries">The roles a holder of the role also holds, in ordinal order. Roles that are not the product's own, such as roles of Cratis Identity, are named too.</param>
/// <param name="OperatorOnly">Whether only the operator may assign the role.</param>
[EventType]
[Public]
[Audience]
public record RoleDeclared(Product Product, EnvironmentName Environment, RoleName Name, string Description, IEnumerable<RoleName> Carries, bool OperatorOnly);
