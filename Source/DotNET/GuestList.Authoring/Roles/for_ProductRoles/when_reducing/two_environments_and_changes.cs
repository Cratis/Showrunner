// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Authoring.Roles.for_ProductRoles.when_reducing;

/// <summary>
/// The same product reports its roles from Staging and from Production, then Production changes the maintainer, drops the
/// reader and reports another operation: each fact changes its own environment only.
/// </summary>
public class two_environments_and_changes : a_product_that_reports<ProductRoles>
{
    async Task Because() => await Happened(
        new RoleDeclared(Guests.Product, Production, "Reader", "Reads the workspace", [], false),
        new RoleDeclared(Guests.Product, Production, "Maintainer", "Runs the workspace", ["Reader"], false),
        new OperationRolesDeclared(Guests.Product, Production, "Command", "Workspaces.Rename", ["Maintainer"], [], [], false),
        new RoleDeclared(Guests.Product, Staging, "Reader", "Reads the workspace", [], false),
        new RoleChanged(Guests.Product, Production, "Maintainer", "Runs the workspace and its billing", ["Reader"], true),
        new RoleNoLongerDeclared(Guests.Product, Production, "Reader"),
        new OperationRolesChanged(Guests.Product, Production, "Command", "Workspaces.Rename", ["Auditor", "Maintainer"], [], [], false),
        new OperationRolesDeclared(Guests.Product, Production, "Query", "Workspaces.Details", [], [], [], true),
        new OperationRolesNoLongerDeclared(Guests.Product, Production, "Query", "Workspaces.Details"));

    [Fact] void should_belong_to_the_product() => Built.Product.ShouldEqual(Guests.Product);
    [Fact] void should_hold_each_environment() => Built.Environments.Select(_ => _.Environment.Value).ShouldEqual(["Production", "Staging"]);
    [Fact] void should_hold_what_production_declares_now() => Built.Environments.First().Roles.Select(_ => _.Name.Value).ShouldEqual(["Maintainer"]);
    [Fact] void should_say_how_the_maintainer_changed() => Built.Environments.First().Roles.Single().OperatorOnly.ShouldBeTrue();
    [Fact] void should_hold_what_the_operation_requires_now() => Built.Environments.First().Operations.Single().Roles.Select(_ => _.Value).ShouldEqual(["Auditor", "Maintainer"]);
    [Fact] void should_keep_the_roles_of_the_other_environment() => Built.Environments.Last().Roles.Select(_ => _.Name.Value).ShouldEqual(["Reader"]);
}
#endif
