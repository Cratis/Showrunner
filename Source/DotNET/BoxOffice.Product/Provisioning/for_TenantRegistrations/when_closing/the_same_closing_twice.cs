// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.given;
using Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing.given;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing;

public class the_same_closing_twice : a_product_that_closes_tenants
{
    static readonly OriginReference Origin = "3c0f6a52-8e1d-4b7a-9f20-5d4e7c1b2a90";

    async Task Because()
    {
        var closing = new TenantClosing(Tenants.Tenant, Origin);
        await _registrations.Closing(closing);
        await _registrations.Closing(closing);
    }

    [Fact] void should_tell_the_product_the_same_origin_each_time() => ClosedByOrigin.Count(closing => closing == (Tenants.Tenant, Origin)).ShouldEqual(2);
}
#endif
