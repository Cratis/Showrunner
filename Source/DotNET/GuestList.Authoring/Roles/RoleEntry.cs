// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Authoring.Roles;

/// <summary>
/// A role a product declares, as the operator reads it.
/// </summary>
/// <param name="Name">The name of the role.</param>
/// <param name="Description">What the role is for, or empty.</param>
/// <param name="Carries">The roles a holder of the role also holds.</param>
/// <param name="OperatorOnly">Whether only the operator may assign the role.</param>
public record RoleEntry(RoleName Name, string Description, IEnumerable<RoleName> Carries, bool OperatorOnly);
