// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.BoxOffice.Contracts.Offers;

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Published by a product when a person in a tenant chooses an offer to buy. The operator prices it, has the payment provider
/// open a checkout, and answers with <see cref="CheckoutOpened"/> or <see cref="CheckoutRefused"/>. Nothing is granted until the
/// payment is confirmed; the seats and modules then arrive as the operator's ordinary decisions.
/// </summary>
/// <param name="TenantId">The tenant that is buying.</param>
/// <param name="Checkout">This attempt.</param>
/// <param name="Offer">The offer chosen.</param>
/// <param name="Interval">How often it is charged.</param>
/// <param name="ReturnPath">Where in the product the customer comes back to after paying.</param>
/// <param name="Buyer">The person buying.</param>
[EventType]
[Public]
[Audience]
public record CheckoutRequested(TenantId TenantId, CheckoutId Checkout, OfferId Offer, BillingInterval Interval, CheckoutReturnPath ReturnPath, Person Buyer);
