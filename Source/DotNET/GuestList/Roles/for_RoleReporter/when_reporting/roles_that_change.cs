// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Contracts.Roles;
using Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.when_reporting;

public class roles_that_change : a_product_reporting_roles
{
    RoleReport _second;
    IReadOnlyList<object> _changes;

    async Task Because()
    {
        await ReporterFor(MaintainerAndReader).Report(_eventStore);
        _second = await ReporterFor(Declares(
            [new DeclaredRole("Maintainer", "Runs the workspace and its billing", ["Reader"], true), new DeclaredRole("Auditor")],
            [new DeclaredOperation("Command", "Workspaces.Rename", ["Maintainer", "Auditor"], [], [], false)])).Report(_eventStore);
        await ReadReported();
        _changes = [.. Facts.Skip(3)];
    }

    [Fact] void should_report_the_change() => _second.ShouldEqual(RoleReport.Reported);
    [Fact] void should_report_only_what_changed() => _changes.Select(fact => fact.GetType()).ToArray().ShouldEqual([typeof(RoleDeclared), typeof(RoleChanged), typeof(RoleNoLongerDeclared), typeof(OperationRolesChanged)]);
    [Fact] void should_say_the_maintainer_is_operator_only_now() => ((RoleChanged)_changes[1]).OperatorOnly.ShouldBeTrue();
    [Fact] void should_declare_the_auditor() => ((RoleDeclared)_changes[0]).Name.Value.ShouldEqual("Auditor");
    [Fact] void should_say_the_reader_is_gone() => ((RoleNoLongerDeclared)_changes[2]).Name.Value.ShouldEqual("Reader");
    [Fact] void should_say_who_may_run_the_operation_now() => ((OperationRolesChanged)_changes[3]).Roles.Select(role => role.Value).ShouldEqual(["Auditor", "Maintainer"]);
}
#endif
