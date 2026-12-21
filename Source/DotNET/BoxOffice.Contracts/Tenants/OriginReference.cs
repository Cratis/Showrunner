// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Tenants;

/// <summary>
/// An operator's reference to where a tenant came from, such as the invitation its organization was created from.
/// The operator chooses it. It is different for every registration and the same on every delivery of one.
/// Box Office never interprets it and passes it on unchanged. It is not an event store.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record OriginReference(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Implicitly converts a <see cref="string"/> to an <see cref="OriginReference"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator OriginReference(string value) => new(value);
}
