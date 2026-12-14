// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Contracts.Roles;

/// <summary>
/// A product reports what a command or a query it did not report before requires of a caller.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the product reports from.</param>
/// <param name="Kind">Whether the operation is a <c>Command</c> or a <c>Query</c>.</param>
/// <param name="Name">The name of the operation: the full type name of a command, the fully qualified name of a query.</param>
/// <param name="Roles">The roles it names, any of which may satisfy a requirement, in ordinal order.</param>
/// <param name="Policies">The authorization policies it names, in ordinal order.</param>
/// <param name="Scopes">The scopes it requires, in ordinal order.</param>
/// <param name="AllowsAnonymous">Whether it allows callers that are not signed in.</param>
[EventType]
[Public]
[Audience]
public record OperationRolesDeclared(
    Product Product,
    EnvironmentName Environment,
    string Kind,
    string Name,
    IEnumerable<RoleName> Roles,
    IEnumerable<string> Policies,
    IEnumerable<string> Scopes,
    bool AllowsAnonymous);
