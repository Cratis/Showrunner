// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductSystems.when_reducing;

/// <summary>
/// The same product reports its systems from Staging and from Production, then Production knows the reports assistant by
/// another name and no longer knows the CRM sync: each fact changes its own environment only, and a system that is no longer
/// declared is no longer offered.
/// </summary>
public class two_environments_and_a_changed_list : a_product_that_reports<ProductSystems>
{
    static readonly SystemDeclaration Crm = new(Guests.Crm, SystemKind.Api, "CRM sync");
    static readonly SystemDeclaration Reports = new(Guests.Reports, SystemKind.Mcp, "Reports assistant");

    async Task Because() => await Happened(
        new SystemDeclared(Guests.Product, Production, Guests.Reports, SystemKind.Mcp, "Reports"),
        new SystemDeclared(Guests.Product, Production, Guests.Crm, SystemKind.Api, "CRM sync"),
        new SystemDeclared(Guests.Product, Staging, Guests.Crm, SystemKind.Api, "CRM sync"),
        new SystemChanged(Guests.Product, Production, Guests.Reports, SystemKind.Mcp, "Reports assistant"),
        new SystemNoLongerDeclared(Guests.Product, Production, Guests.Crm));

    [Fact] void should_belong_to_the_product() => Built.Product.ShouldEqual(Guests.Product);
    [Fact] void should_hold_each_environment() => Built.Environments.Select(_ => _.Environment.Value).ShouldEqual(["Production", "Staging"]);
    [Fact] void should_hold_what_production_knows_now() => Built.Environments.First().Systems.ShouldContainOnly(Reports);
    [Fact] void should_keep_the_list_of_the_other_environment() => Built.Environments.Last().Systems.ShouldContainOnly(Crm);
    [Fact] void should_say_which_kind_each_system_is() => Built.Environments.First().Systems.Single().Kind.ShouldEqual(SystemKind.Mcp);
}
#endif
