// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;

namespace Cratis.Showrunner.GuestList.Authoring.Availability.for_ProductAvailability.when_reducing;

/// <summary>
/// The same product reports from Staging and from Production: each environment keeps what it declares, and the audiences
/// that count are the primary environment's.
/// </summary>
public class two_environments : a_product_that_reports<ProductAvailability>
{
    async Task Because() => await Happened(
        Declares(Production, Guests.Plus),
        Declares(Staging, Guests.Plus),
        Declares(Staging, Guests.Preview),
        NoLongerDeclares(Production, Guests.Preview));

    [Fact] void should_hold_each_environment() => Built.Environments.Select(_ => _.Environment.Value).ShouldEqual(["Production", "Staging"]);
    [Fact] void should_keep_what_production_declares() => Built.Environments.First().Audiences.Select(_ => _.Name.Value).ShouldEqual(["Plus"]);
    [Fact] void should_keep_what_staging_declares_in_order() => Built.Environments.Last().Audiences.Select(_ => _.Name.Value).ShouldEqual(["Plus", "Preview"]);
    [Fact] void should_count_the_primary_environment() => Built.DeclaredAudiences(Production)!.Select(_ => _.Value).ShouldEqual(["Plus"]);
    [Fact] void should_know_nothing_of_an_environment_that_did_not_report() => Built.DeclaredAudiences("Canary").ShouldBeNull();
    [Fact] void should_record_a_change_for_each_fact() => Built.Changes.Select(_ => _.Environment.Value).ShouldEqual(["Production", "Staging", "Staging", "Production"]);
    [Fact] void should_say_what_the_last_fact_removed() => Built.Changes.Last().Removed.Select(_ => _.Name).ShouldEqual(["Preview"]);
}
#endif
