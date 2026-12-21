// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.given;
using Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing.given;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing;

public class a_closing_that_names_its_origin : a_product_that_closes_tenants
{
    static readonly OriginReference Origin = "3c0f6a52-8e1d-4b7a-9f20-5d4e7c1b2a90";

    async Task Because() => await _registrations.Closing(new TenantClosing(Tenants.Tenant, Origin));

    [Fact] void should_tell_the_product_where_the_closing_tenant_came_from() => ClosedByOrigin.Single().ShouldEqual((Tenants.Tenant, Origin));
    [Fact] void should_not_tell_the_product_by_tenant_only() => ClosedByTenant.ShouldBeEmpty();
}
#endif
