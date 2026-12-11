// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Where in the product the customer comes back to after paying, as a path that starts with a slash. The operator joins it to the product's own public address; a product cannot send a customer to another site.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record CheckoutReturnPath(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents an unset <see cref="CheckoutReturnPath"/>.
    /// </summary>
    public static readonly CheckoutReturnPath NotSet = new(string.Empty);

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="CheckoutReturnPath"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator CheckoutReturnPath(string value) => new(value);
}
