// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;

namespace Cratis.Showrunner.BoxOffice.Checkout;

/// <summary>
/// A person in the tenant chose an offer to buy. It is reported to the operator as <c>CheckoutRequested</c>.
/// </summary>
/// <param name="Checkout">This attempt.</param>
/// <param name="Offer">The offer chosen.</param>
/// <param name="Interval">How often it is charged.</param>
/// <param name="ReturnPath">Where in the product the customer comes back to after paying.</param>
/// <param name="Buyer">The person buying.</param>
[EventType]
public record CheckoutStarted(CheckoutId Checkout, OfferId Offer, BillingInterval Interval, CheckoutReturnPath ReturnPath, Person Buyer);
