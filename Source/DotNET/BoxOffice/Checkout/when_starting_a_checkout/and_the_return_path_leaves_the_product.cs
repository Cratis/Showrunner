// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.given;
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;

namespace Cratis.Showrunner.BoxOffice.Checkout.when_starting_a_checkout;

public class and_the_return_path_leaves_the_product : a_seat_command<StartCheckout>
{
    void Establish() => _scenario.AllowGeneration();

    async Task Because() => _result = await _scenario.Execute(new StartCheckout(Guid.NewGuid(), BillingInterval.Monthly, "//evil.example/pay"));

    [Fact] void should_be_refused() => _result.IsValid.ShouldBeFalse();
    [Fact] void should_append_nothing() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
