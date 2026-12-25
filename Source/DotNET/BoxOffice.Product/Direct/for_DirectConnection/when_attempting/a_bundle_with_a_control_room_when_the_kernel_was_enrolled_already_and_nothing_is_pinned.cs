// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_bundle_with_a_control_room_when_the_kernel_was_enrolled_already_and_nothing_is_pinned : a_direct_connection
{
    DirectAttemptResult _result;

    async Task Because()
    {
        _enrollment.Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>()).Returns(new DirectRedemptionResult(DirectRedemption.Redeemed, Endpoint, false));
        Connects(DirectLinkHealth.Healthy);
        var bundle = new ControlRoomEnrollmentBundle("not-a-code-anyone-made", ControlRoomCodeAt("https://attacker.example.net")).Format();
        _result = await _connection.Attempt(bundle, null, CancellationToken.None);
    }

    [Fact] void should_report_the_link_that_was_there() => _result.ShouldEqual(DirectAttemptResult.Connected);
    [Fact] void should_leave_the_control_room_alone() => _controlRooms.DidNotReceive().Register(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
