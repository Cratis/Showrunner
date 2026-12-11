// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Checkout;

/// <summary>
/// Published by the operator when it will not open a checkout for a <see cref="CheckoutRequested"/>, for a reason retrying will not
/// change, such as an offer that is no longer sold, or a payment provider that is not set up.
/// </summary>
/// <param name="TenantId">The tenant that was buying.</param>
/// <param name="Checkout">The attempt this answers.</param>
/// <param name="Reason">Why there is no checkout.</param>
[EventType]
[Public]
[Audience]
public record CheckoutRefused(TenantId TenantId, CheckoutId Checkout, CheckoutRefusal Reason);
