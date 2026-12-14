// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Contracts.Roles;
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class roles_for_the_first_time : a_product_reporting_roles
{
    RoleReport _report;

    async Task Because()
    {
        _report = await ReporterFor(MaintainerAndReader).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report() => _report.ShouldEqual(RoleReport.Reported);
    [Fact] void should_declare_each_role_and_the_operation() => Facts.Select(fact => fact.GetType()).ToArray().ShouldEqual([typeof(RoleDeclared), typeof(RoleDeclared), typeof(OperationRolesDeclared)]);
    [Fact] void should_say_everything_about_the_maintainer() => ((RoleDeclared)Facts[0]).Description.ShouldEqual("Runs the workspace");
    [Fact] void should_say_what_the_maintainer_carries() => ((RoleDeclared)Facts[0]).Carries.Select(role => role.Value).ShouldEqual(["Reader"]);
    [Fact] void should_name_the_product_and_the_environment() => ((RoleDeclared)Facts[0]).Environment.Value.ShouldEqual("Staging");
    [Fact] void should_name_the_roles_the_operation_requires() => ((OperationRolesDeclared)Facts[2]).Roles.Select(role => role.Value).ShouldEqual(["Maintainer"]);
}
#endif
