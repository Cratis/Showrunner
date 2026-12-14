// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Authoring.Roles;

/// <summary>
/// What a command or a query of a product requires, as the operator reads it.
/// </summary>
/// <param name="Kind">Whether the operation is a <c>Command</c> or a <c>Query</c>.</param>
/// <param name="Name">The name of the operation.</param>
/// <param name="Roles">The roles it names.</param>
/// <param name="Policies">The authorization policies it names.</param>
/// <param name="Scopes">The scopes it requires.</param>
/// <param name="AllowsAnonymous">Whether it allows callers that are not signed in.</param>
public record OperationEntry(string Kind, string Name, IEnumerable<RoleName> Roles, IEnumerable<string> Policies, IEnumerable<string> Scopes, bool AllowsAnonymous);
