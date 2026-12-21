// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.when_closing.given;

public class a_product_that_closes_tenants : Specification
{
    readonly ClosingProduct _product = new();

    protected TenantRegistrations _registrations;

    protected IReadOnlyList<TenantId> ClosedByTenant => _product.ClosedByTenant;

    protected IReadOnlyList<(TenantId Tenant, OriginReference Origin)> ClosedByOrigin => _product.ClosedByOrigin;

    void Establish() => _registrations = new(
        Substitute.For<IChronicleClient>(),
        Substitute.For<IProvisionTenants>(),
        Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantRegistrations>.Instance,
        _product);

    sealed class ClosingProduct : IClosingTenants
    {
        public List<TenantId> ClosedByTenant { get; } = [];

        public List<(TenantId Tenant, OriginReference Origin)> ClosedByOrigin { get; } = [];

        public Task Closing(TenantId tenant, CancellationToken cancellationToken = default)
        {
            ClosedByTenant.Add(tenant);
            return Task.CompletedTask;
        }

        public Task Closing(TenantId tenant, OriginReference origin, CancellationToken cancellationToken = default)
        {
            ClosedByOrigin.Add((tenant, origin));
            return Task.CompletedTask;
        }
    }
}
#endif
