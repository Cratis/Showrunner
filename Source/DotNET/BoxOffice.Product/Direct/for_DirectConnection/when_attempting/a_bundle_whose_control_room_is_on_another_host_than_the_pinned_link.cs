// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_bundle_whose_control_room_is_on_another_host_than_the_pinned_link : a_direct_connection
{
    DirectAttemptResult _result;

    async Task Because()
    {
        _options.Direct.ExpectedEndpointHost = "chronicle.example.com";
        Redeems();
        Connects(DirectLinkHealth.Healthy);
        var bundle = new ControlRoomEnrollmentBundle("kernel-code", ControlRoomCodeAt("https://attacker.example.net")).Format();
        _result = await _connection.Attempt(bundle, null, CancellationToken.None);
    }

    [Fact] void should_still_link_chronicle() => _result.ShouldEqual(DirectAttemptResult.Connected);
    [Fact] void should_leave_the_control_room_alone() => _controlRooms.DidNotReceive().Register(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
}
#endif
