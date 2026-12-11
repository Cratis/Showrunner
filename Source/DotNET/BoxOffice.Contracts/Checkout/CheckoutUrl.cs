// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Where the customer is sent to pay.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record CheckoutUrl(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents an unset <see cref="CheckoutUrl"/>.
    /// </summary>
    public static readonly CheckoutUrl NotSet = new(string.Empty);

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="CheckoutUrl"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator CheckoutUrl(string value) => new(value);
}
