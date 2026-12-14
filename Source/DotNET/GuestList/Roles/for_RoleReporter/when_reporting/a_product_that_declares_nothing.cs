// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class a_product_that_declares_nothing : a_product_reporting_roles
{
    RoleReport _report;

    async Task Because()
    {
        _report = await ReporterFor(RoleDeclarations.Empty).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_have_nothing_to_report() => _report.ShouldEqual(RoleReport.NothingDeclared);
    [Fact] void should_report_nothing() => _reported.ShouldBeEmpty();
}
#endif
