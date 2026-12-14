// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Contracts.Roles;

/// <summary>
/// The name of a role a product declares. Role names are case-sensitive.
/// </summary>
/// <param name="Value">The name.</param>
public record RoleName(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents an unset <see cref="RoleName"/>.
    /// </summary>
    public static readonly RoleName NotSet = new(string.Empty);

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="RoleName"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator RoleName(string value) => new(value);
}
