// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.given;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_registering;

public class a_tenant_registered_from_an_origin : a_tenant_registration
{
    static readonly OriginReference Origin = "3c0f6a52-8e1d-4b7a-9f20-5d4e7c1b2a90";

    async Task Because() => await _registrations.Registered(Registered with { Origin = Origin }, _context);

    [Fact] void should_tell_the_product_where_the_tenant_came_from() =>
        _provisioner.Received(1).Provision(Arg.Is<TenantToProvision>(tenant => tenant.Origin == Origin), Arg.Any<CancellationToken>());
}
#endif
