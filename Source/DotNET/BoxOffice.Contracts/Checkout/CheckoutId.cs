// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Identifies one checkout: one attempt by a tenant to buy an offer. The product makes it up when the customer chooses, and
/// the operator's answer carries it back, so the product can tell which attempt was answered.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record CheckoutId(Guid Value) : ConceptAs<Guid>(Value), IGeneratable<CheckoutId>
{
    /// <summary>
    /// Implicitly converts a <see cref="Guid"/> to a <see cref="CheckoutId"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator CheckoutId(Guid value) => new(value);

    /// <summary>
    /// Creates a new <see cref="CheckoutId"/>.
    /// </summary>
    /// <returns>A new <see cref="CheckoutId"/>.</returns>
    public static CheckoutId New() => new(GenerateValue.Uuid());
}
