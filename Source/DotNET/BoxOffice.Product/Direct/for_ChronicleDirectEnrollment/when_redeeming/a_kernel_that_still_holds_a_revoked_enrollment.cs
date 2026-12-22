// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_redeeming;

// After Cratis Direct revoked an enrollment and made a new one, the kernel still reports itself enrolled until it dials again.
public class a_kernel_that_still_holds_a_revoked_enrollment : a_chronicle_direct_enrollment
{
    const string NewEndpoint = "https://chronicle.example.com:35001";
    DirectRedemptionResult _result;

    async Task Because()
    {
        Status(Enrolled());
        _federation.Redeem(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Redemption(NewEndpoint));
        _result = await _enrollment.Redeem(Request(Code(NewEndpoint), expectedHost: Host), CancellationToken.None);
    }

    [Fact] void should_be_redeemed() => _result.Outcome.ShouldEqual(DirectRedemption.Redeemed);
    [Fact] void should_use_the_pasted_code_to_replace_the_enrollment() => _federation.Received(1).Redeem(Code(NewEndpoint), Arg.Any<CancellationToken>());
    [Fact] void should_report_the_endpoint_of_the_new_enrollment() => _result.Endpoint.ShouldEqual(NewEndpoint);
}
#endif
