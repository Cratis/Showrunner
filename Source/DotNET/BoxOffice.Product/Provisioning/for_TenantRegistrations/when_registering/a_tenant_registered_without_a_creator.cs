// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.given;
using Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.given;
using Cratis.Showrunner.BoxOffice.Receiving;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_registering;

public class a_tenant_registered_without_a_creator : a_tenant_registration
{
    async Task Because()
    {
        await _registrations.Registered(Registered with { Creator = Person.None, CreatorRole = string.Empty }, _context);
        await Read();
    }

    [Fact] void should_still_ask_the_product_to_create_the_tenant() => _provisioner.Received(1).Provision(Arg.Is<TenantToProvision>(_ => _.Tenant == Tenants.Tenant && !_.Creator.IsKnown()), Arg.Any<CancellationToken>());
    [Fact] void should_report_the_tenant_ready_as_usual() => _outbox.Single().Content.ShouldEqual(new TenantProvisioned(Tenants.Tenant));
    [Fact] void should_still_tell_the_tenant_which_organization_it_is() => _tenantEvents.Select(_ => _.Content).OfType<TenantOrganizationIdentified>().Single().Organization.ShouldEqual(Tenants.Organization);
    [Fact] void should_not_invent_a_creator() => _tenantEvents.Select(_ => _.Content).OfType<TenantCreatorIdentified>().ShouldBeEmpty();
}
#endif
