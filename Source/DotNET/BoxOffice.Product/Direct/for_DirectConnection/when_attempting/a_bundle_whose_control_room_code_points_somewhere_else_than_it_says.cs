// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_bundle_whose_control_room_code_points_somewhere_else_than_it_says : a_direct_connection
{
    DirectAttemptResult _result;

    async Task Because()
    {
        _options.Direct.TunnelEndpoint = Tunnel;
        Redeems();
        var bundle = new ControlRoomEnrollmentBundle("kernel-code", ControlRoomCodeAt("https://attacker.example.net"), Tunnel).Format();
        _result = await _connection.Attempt(bundle, null, CancellationToken.None);
    }

    [Fact] void should_refuse_it() => _result.ShouldEqual(DirectAttemptResult.EndpointRefused);
    [Fact] void should_spend_no_code() => _enrollment.DidNotReceive().Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>());
    [Fact] void should_not_set_up_the_control_room() => _controlRooms.DidNotReceive().Register(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
