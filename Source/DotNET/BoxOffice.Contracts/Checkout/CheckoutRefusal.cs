// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Why the operator did not open a checkout, in words the product can show to the customer.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record CheckoutRefusal(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents an unset <see cref="CheckoutRefusal"/>.
    /// </summary>
    public static readonly CheckoutRefusal NotSet = new(string.Empty);

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="CheckoutRefusal"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator CheckoutRefusal(string value) => new(value);
}
