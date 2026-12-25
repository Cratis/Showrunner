// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning;

/// <summary>
/// What the operator asked the product to create.
/// </summary>
/// <param name="Tenant">The tenant to create: the name of its Chronicle namespace.</param>
/// <param name="Name">The name of the tenant as a person reads it.</param>
/// <param name="Creator">The person who registered the tenant, or <see cref="Person.None"/> when the operator registered it before anyone signed in: create the tenant with no initial member.</param>
/// <param name="CreatorRole">The role the creator holds in the tenant; empty when there is no creator.</param>
public record TenantToProvision(TenantId Tenant, TenantName Name, Person Creator, TenantRole CreatorRole)
{
    /// <summary>
    /// Where the tenant came from, as the operator told it at registration: the same reference a closing of this
    /// registration carries. <see langword="null"/> when the operator told none.
    /// </summary>
    public OriginReference? Origin { get; init; }
}
