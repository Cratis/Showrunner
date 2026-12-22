// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Federation;
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_redeeming;

public class a_kernel_that_is_enrolled_already_and_a_code_that_is_spent : a_chronicle_direct_enrollment
{
    DirectRedemptionResult _result;

    async Task Because()
    {
        Status(Enrolled());
        _federation.Redeem(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns<FederationRedemption>(_ => throw new InvalidOperationException("The code was spent already."));
        _result = await _enrollment.Redeem(Request(Code(), expectedHost: Host), CancellationToken.None);
    }

    [Fact] void should_be_reported_as_redeemed() => _result.Outcome.ShouldEqual(DirectRedemption.Redeemed);
    [Fact] void should_report_the_endpoint_of_the_enrollment() => _result.Endpoint.ShouldEqual(Endpoint);
    [Fact] void should_tell_the_kernel_which_event_store_the_link_feeds() => _federation.Received(1).ConfigureDial(LocalEventStore, "Direct", "Default", true, null, Arg.Any<CancellationToken>());
    [Fact] void should_have_tried_the_code_first() => _federation.Received(1).Redeem(Code(), Arg.Any<CancellationToken>());
}
#endif
