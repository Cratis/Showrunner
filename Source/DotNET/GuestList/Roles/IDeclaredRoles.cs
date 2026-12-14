// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// Defines where the roles a product declares come from.
/// </summary>
/// <remarks>
/// The default, <see cref="ArcDeclaredRoles"/>, reads the authorization manifest of Cratis Arc, so a product that declares its
/// roles as types, with <c>[DeclareRole]</c> or with the builder reports them without more. Register another
/// implementation before <c>AddGuestListRoles</c> to report roles from somewhere else, such as an application that is not
/// built on Arc; <see cref="InMemoryDeclaredRoles"/> is one to give the roles to.
/// </remarks>
public interface IDeclaredRoles
{
    /// <summary>
    /// Gets what the product declares now.
    /// </summary>
    RoleDeclarations Current { get; }
}
