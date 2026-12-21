// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.given;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_IClosingTenants;

public class when_closing_with_an_origin : Specification
{
    readonly ProductThatClosesByTenant _product = new();

    async Task Because() => await ((IClosingTenants)_product).Closing(Tenants.Tenant, new OriginReference("3c0f6a52-8e1d-4b7a-9f20-5d4e7c1b2a90"));

    [Fact] void should_tear_the_tenant_down() => _product.ClosedTenant.ShouldEqual(Tenants.Tenant);

    sealed class ProductThatClosesByTenant : IClosingTenants
    {
        public TenantId? ClosedTenant { get; private set; }

        public Task Closing(TenantId tenant, CancellationToken cancellationToken = default)
        {
            ClosedTenant = tenant;
            return Task.CompletedTask;
        }
    }
}
#endif
