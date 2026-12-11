// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Checkout;

/// <summary>
/// Where an attempt to buy stands.
/// </summary>
public enum CheckoutStatus
{
    /// <summary>
    /// The operator has not answered yet.
    /// </summary>
    Waiting = 0,

    /// <summary>
    /// The operator opened a checkout; the customer is sent to it.
    /// </summary>
    Open = 1,

    /// <summary>
    /// The operator will not open a checkout.
    /// </summary>
    Refused = 2
}
