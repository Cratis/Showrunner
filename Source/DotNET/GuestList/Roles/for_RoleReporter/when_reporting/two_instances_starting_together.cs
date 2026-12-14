// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class two_instances_starting_together : a_product_reporting_roles
{
    async Task Because()
    {
        await Task.WhenAll(ReporterFor(MaintainerAndReader).Report(_eventStore), ReporterFor(MaintainerAndReader).Report(_eventStore));
        await ReadReported();
    }

    [Fact] void should_report_each_fact_once() => _reported.Count.ShouldEqual(3);
}
#endif
