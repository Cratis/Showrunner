// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing.given;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing;

public class a_product_that_takes_part : a_product_that_closes_tenants
{
    const string TenantWithNoOrigin = "fjord-logistics";
    const string TenantWithBlankOrigin = "fjord-transport";

    async Task Because()
    {
        await _registrations.Closing(new TenantClosing(new TenantId(TenantWithNoOrigin)));
        await _registrations.Closing(new TenantClosing(new TenantId(TenantWithBlankOrigin), new OriginReference(" ")));
    }

    [Theory]
    [InlineData(TenantWithNoOrigin)]
    [InlineData(TenantWithBlankOrigin)]
    void should_tell_the_product_the_tenant_is_closing(string tenant) =>
        ClosedByTenant.Count(closed => closed.Value == tenant).ShouldEqual(1);

    [Fact] void should_not_name_an_origin() => ClosedByOrigin.ShouldBeEmpty();
}
#endif
