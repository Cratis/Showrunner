// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class from_another_environment : a_product_reporting_roles
{
    RoleReport _production;

    async Task Because()
    {
        await ReporterFor(MaintainerAndReader, "Staging").Report(_eventStore);
        _production = await ReporterFor(MaintainerAndReader, "Production").Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_in_the_other_environment_as_well() => _production.ShouldEqual(RoleReport.Reported);
    [Fact] void should_report_every_fact_for_each_environment() => _reported.Count.ShouldEqual(6);
}
#endif
