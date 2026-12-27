// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Contracts.Roles;
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class roles_for_the_owner_of_the_solution : a_product_reporting_roles
{
    static readonly RoleDeclarations _declared = Declares([new DeclaredRole("Support", "Helps customers", [], false, true), new DeclaredRole("Reader")], []);
    RoleReport _second;

    async Task Because()
    {
        await ReporterFor(_declared).Report(_eventStore);
        _second = await ReporterFor(_declared).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_the_set_of_system_owner_roles_with_the_roles() => Facts.Select(fact => fact.GetType()).ToArray().ShouldEqual([typeof(RoleDeclared), typeof(RoleDeclared), typeof(SystemOwnerRolesChanged)]);
    [Fact] void should_name_only_the_system_owner_roles() => ((SystemOwnerRolesChanged)Facts[2]).Roles.Select(role => role.Value).ShouldEqual(["Support"]);
    [Fact] void should_report_nothing_more_when_the_set_is_the_same() => _second.ShouldEqual(RoleReport.Unchanged);
}
#endif
