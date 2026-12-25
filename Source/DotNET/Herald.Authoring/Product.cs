// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring;

/// <summary>
/// Identifies the product a decision is for. An operator store serves several products, and a product hears only the
/// decisions made for it: the product is the audience the decisions are addressed to and the event source they are
/// recorded under.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record Product(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents an unset <see cref="Product"/>.
    /// </summary>
    public static readonly Product NotSet = new(string.Empty);

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="Product"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator Product(string value) => new(value);
}
