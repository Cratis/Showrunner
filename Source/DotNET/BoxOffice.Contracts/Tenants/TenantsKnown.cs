// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Tenants;

/// <summary>
/// The tenants a product has, as the product holds them. The product reports it whenever the set changes and once a day while it does
/// not, so the operator learns the tenants the product already had before it was connected, and the ones it creates itself.
/// </summary>
/// <remarks>
/// A snapshot and not a change: the operator replaces what it holds for the product, so a tenant that is gone from the list is
/// no longer one of the product's.
/// </remarks>
/// <param name="Tenants">Every tenant the product has.</param>
[EventType]
[Public]
[Audience]
public record TenantsKnown(IEnumerable<KnownTenant> Tenants);
