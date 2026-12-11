// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Published by the operator when it has opened a checkout for a <see cref="CheckoutRequested"/>. The product sends the customer
/// to the address.
/// </summary>
/// <param name="TenantId">The tenant that is buying.</param>
/// <param name="Checkout">The attempt this answers.</param>
/// <param name="Url">Where the customer pays.</param>
[EventType]
[Public]
[Audience]
public record CheckoutOpened(TenantId TenantId, CheckoutId Checkout, CheckoutUrl Url);
