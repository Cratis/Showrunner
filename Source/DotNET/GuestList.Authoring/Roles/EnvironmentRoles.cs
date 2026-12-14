// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Roles;

/// <summary>
/// The roles a product declares in one environment.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="DeclaredAt">When the environment last reported a change.</param>
/// <param name="Roles">The declared roles, ordered by name.</param>
/// <param name="Operations">The commands and queries and what they require, ordered by kind and name.</param>
public record EnvironmentRoles(EnvironmentName Environment, DateTimeOffset DeclaredAt, IEnumerable<RoleEntry> Roles, IEnumerable<OperationEntry> Operations);
