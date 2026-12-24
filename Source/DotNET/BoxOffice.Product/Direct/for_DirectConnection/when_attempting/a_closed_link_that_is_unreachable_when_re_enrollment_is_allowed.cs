// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_closed_link_that_is_unreachable_when_re_enrollment_is_allowed : a_direct_connection
{
    DirectLinkState _state;
    DirectAttemptResult _replaced;

    async Task Because()
    {
        _options.Direct.AllowReenrollment = true;
        Redeems();
        Connects(DirectLinkHealth.Healthy);
        await _connection.Attempt(Code, null, CancellationToken.None);
        Connects(DirectLinkHealth.Unreachable);
        _state = await _connection.Current(CancellationToken.None);
        ((IDirectEnrollmentVerifiesAfterRedeeming)_enrollment).VerifyAfterRedeeming(Arg.Any<CancellationToken>()).Returns(DirectLinkHealth.Healthy);
        _replaced = await _connection.Attempt(Code, null, CancellationToken.None);
    }

    [Fact] void should_offer_the_page_again_so_a_new_code_can_be_pasted() => _state.Stage.ShouldEqual(DirectLinkStage.Redeemed);
    [Fact] void should_connect_with_a_new_code() => _replaced.ShouldEqual(DirectAttemptResult.Connected);
    [Fact] void should_redeem_the_new_code() => _enrollment.Received(2).Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>());
}
#endif
