// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductParts.when_reducing;

/// <summary>
/// The same product reports its parts from Staging and from Production, and Production no longer has a feature and has a
/// screen where it had a query: each fact changes its own environment only, and a part that is no longer declared is no
/// longer offered.
/// </summary>
public class two_environments_and_a_changed_list : a_product_that_reports<ProductParts>
{
    async Task Because() => await Happened(
        new ModuleDeclared(Guests.Product, Production, "Fleet", "Fleet"),
        new FeatureDeclared(Guests.Product, Production, Guests.FleetReports, "Reports"),
        new QueryDeclared(Guests.Product, Production, "Fleet/Overview", "Overview"),
        new ModuleDeclared(Guests.Product, Staging, "Fleet", "Fleet"),
        new FeatureNoLongerDeclared(Guests.Product, Production, Guests.FleetReports),
        new QueryNoLongerDeclared(Guests.Product, Production, "Fleet/Overview"),
        new ScreenDeclared(Guests.Product, Production, "Fleet/Overview", "Overview"));

    [Fact] void should_belong_to_the_product() => Built.Product.ShouldEqual(Guests.Product);
    [Fact] void should_hold_each_environment() => Built.Environments.Select(_ => _.Environment.Value).ShouldEqual(["Production", "Staging"]);
    [Fact] void should_hold_what_production_has_now() => Built.Environments.First().Parts.ShouldEqual([new PartDeclaration("Module", "Fleet", "Fleet"), new PartDeclaration("Screen", "Fleet/Overview", "Overview")]);
    [Fact] void should_keep_the_parts_of_the_other_environment() => Built.Environments.Last().Parts.ShouldEqual([new PartDeclaration("Module", "Fleet", "Fleet")]);
}
#endif
