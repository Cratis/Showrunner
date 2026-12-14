// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// Represents an <see cref="IDeclaredRoles"/> that holds what it was given. It declares nothing until it is given something.
/// </summary>
public class InMemoryDeclaredRoles : IDeclaredRoles
{
    volatile RoleDeclarations _current = RoleDeclarations.Empty;

    /// <inheritdoc/>
    public RoleDeclarations Current => _current;

    /// <summary>
    /// Sets what the product declares.
    /// </summary>
    /// <param name="roles">The declared roles.</param>
    /// <param name="operations">The commands and queries and what they require.</param>
    public void Set(IEnumerable<DeclaredRole> roles, IEnumerable<DeclaredOperation>? operations = null) =>
        _current = new([.. roles], [.. operations ?? []]);
}
