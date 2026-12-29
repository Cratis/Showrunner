// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.BoxOffice.Product.Provisioning;

namespace Cratis.Showrunner.BoxOffice.Product.for_KnownTenantsReporter;

public class when_reading_the_tenants_of_the_product : Specification
{
    IReadOnlyList<KnownTenant> _tenants;
    Cratis.Chronicle.EventSequences.IdempotencyKey _sameDay;
    Cratis.Chronicle.EventSequences.IdempotencyKey _otherSet;
    Cratis.Chronicle.EventSequences.IdempotencyKey _nextDay;
    Cratis.Chronicle.EventSequences.IdempotencyKey _first;

    void Because()
    {
        _tenants = KnownTenantsReporter.TenantsOf([EventStoreNamespaceName.Default, new("zeta"), new("alpha")]);
        _first = KnownTenantsReporter.KeyFor(_tenants, new(2026, 12, 29));
        _sameDay = KnownTenantsReporter.KeyFor([.. _tenants.Reverse()], new(2026, 12, 29));
        _otherSet = KnownTenantsReporter.KeyFor([_tenants[0]], new(2026, 12, 29));
        _nextDay = KnownTenantsReporter.KeyFor(_tenants, new(2026, 12, 30));
    }

    [Fact] void should_leave_the_default_namespace_out() => _tenants.Select(tenant => tenant.TenantId.Value).ShouldEqual(["alpha", "zeta"]);
    [Fact] void should_name_a_tenant_by_its_id() => _tenants.All(tenant => tenant.Name.Value == tenant.TenantId.Value).ShouldBeTrue();
    [Fact] void should_report_the_same_tenants_once_on_a_day() => _sameDay.ShouldEqual(_first);
    [Fact] void should_report_other_tenants_again() => _otherSet.ShouldNotEqual(_first);
    [Fact] void should_report_the_same_tenants_again_the_next_day() => _nextDay.ShouldNotEqual(_first);
}
#endif
