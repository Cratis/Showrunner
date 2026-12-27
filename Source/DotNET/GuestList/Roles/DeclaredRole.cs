// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// A role a product declares.
/// </summary>
/// <param name="Name">The name of the role. Role names are case-sensitive.</param>
/// <param name="Description">What the role is for, or empty.</param>
/// <param name="Carries">The roles a holder of the role also holds.</param>
/// <param name="OperatorOnly">Whether only the operator may assign the role.</param>
/// <param name="SystemOwner">Whether the role belongs to the organization that owns the solution, such as its support staff.</param>
public record DeclaredRole(RoleName Name, string Description, IEnumerable<RoleName> Carries, bool OperatorOnly, bool SystemOwner = false)
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeclaredRole"/> record that declares only a name.
    /// </summary>
    /// <param name="name">The name of the role.</param>
    public DeclaredRole(RoleName name)
        : this(name, string.Empty, [], false)
    {
    }
}
