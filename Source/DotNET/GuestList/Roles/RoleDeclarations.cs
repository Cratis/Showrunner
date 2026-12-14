// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// The roles a product declares and what its commands and queries require.
/// </summary>
/// <param name="Roles">The declared roles.</param>
/// <param name="Operations">The commands and queries.</param>
public record RoleDeclarations(IEnumerable<DeclaredRole> Roles, IEnumerable<DeclaredOperation> Operations)
{
    /// <summary>
    /// Gets declarations of nothing.
    /// </summary>
    public static readonly RoleDeclarations Empty = new([], []);

    /// <summary>
    /// Gets a value indicating whether nothing is declared.
    /// </summary>
    public bool IsEmpty => !Roles.Any() && !Operations.Any();
}
