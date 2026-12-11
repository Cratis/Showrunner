// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.given;
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;
using Cratis.Showrunner.BoxOffice.Seats;

namespace Cratis.Showrunner.BoxOffice.Checkout.when_starting_a_checkout;

public class and_the_return_path_is_in_the_product : a_seat_command<StartCheckout>
{
    static readonly OfferId _offer = new(Guid.Parse("5c1a0003-0000-4000-8000-000000000003"));

    void Establish() => _scenario.PinGeneratedValue("checkout", new CheckoutId(Guid.Parse("c0000000-0000-4000-8000-000000000001")));

    async Task Because() => _result = await _scenario.Execute(new StartCheckout(_offer, BillingInterval.Monthly, "/settings/billing"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_append_one_fact() => _scenario.AppendedEvents.Count().ShouldEqual(1);
    [Fact] void should_record_what_was_chosen() => ((CheckoutStarted)_scenario.AppendedEvents.Single().Event.Content).Offer.ShouldEqual(_offer);
    [Fact] void should_record_the_signed_in_user_as_the_buyer() => SeatHolder.Of(((CheckoutStarted)_scenario.AppendedEvents.Single().Event.Content).Buyer).ShouldEqual(SeatHolder.Of(Tenants.Ada));
    [Fact] void should_protect_the_buyer() => _scenario.AppendedEvents.Single().Event.Context.Subject.ShouldEqual(PersonSubjects.For(Tenants.Ada));
}
#endif
