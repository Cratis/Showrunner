// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_redeeming;

public class a_kernel_that_cannot_be_told_to_dial : a_chronicle_direct_enrollment
{
    DirectRedemptionResult _result;

    async Task Because()
    {
        _federation.Redeem(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Redemption());
        _federation.ConfigureDial(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<IEnumerable<string>?>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("the kernel does not know the command"));
        _result = await _enrollment.Redeem(Request(Code(), expectedHost: Host), CancellationToken.None);
    }

    [Fact] void should_still_be_redeemed() => _result.Outcome.ShouldEqual(DirectRedemption.Redeemed);
}
#endif
