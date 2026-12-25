// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_bundle_whose_control_room_cannot_be_read : a_direct_connection
{
    DirectAttemptResult _result;

    async Task Because()
    {
        Redeems();
        _result = await _connection.Attempt(new ControlRoomEnrollmentBundle("kernel-code", "not-a-control-room-code").Format(), null, CancellationToken.None);
    }

    [Fact] void should_refuse_the_code() => _result.ShouldEqual(DirectAttemptResult.CodeRefused);
    [Fact] void should_spend_no_code() => _enrollment.DidNotReceive().Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>());
}
#endif
