// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Contracts.Tenants;

/// <summary>
/// A tenant a product has.
/// </summary>
/// <param name="TenantId">The tenant, by the id the product knows it by.</param>
/// <param name="Name">What the tenant is called.</param>
public record KnownTenant(TenantId TenantId, TenantName Name);
