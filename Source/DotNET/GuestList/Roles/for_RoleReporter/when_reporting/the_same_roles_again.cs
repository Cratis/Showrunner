// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class the_same_roles_again : a_product_reporting_roles
{
    RoleReport _second;

    async Task Because()
    {
        await ReporterFor(MaintainerAndReader).Report(_eventStore);
        _second = await ReporterFor(Declares(
            [new DeclaredRole("Reader"), new DeclaredRole("Maintainer", "Runs the workspace", ["Reader"], false)],
            [new DeclaredOperation("Command", "Workspaces.Rename", ["Maintainer"], [], [], false)])).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_find_nothing_to_report() => _second.ShouldEqual(RoleReport.Unchanged);
    [Fact] void should_not_report_anything_twice() => _reported.Count.ShouldEqual(3);
}
#endif
