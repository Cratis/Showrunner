// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_bundle_with_a_control_room : a_direct_connection
{
    DirectAttemptResult _result;

    async Task Because()
    {
        Redeems();
        Connects(DirectLinkHealth.Healthy);
        var bundle = new ControlRoomEnrollmentBundle("kernel-code", "control-room-code", "https://tunnel.example.com").Format();
        _result = await _connection.Attempt(bundle, null, CancellationToken.None);
    }

    [Fact] void should_connect() => _result.ShouldEqual(DirectAttemptResult.Connected);
    [Fact] void should_redeem_only_the_code_of_the_kernel_with_chronicle() => _enrollment.Received(1).Redeem(Arg.Is<DirectEnrollmentRequest>(request => request.Code == "kernel-code"), Arg.Any<CancellationToken>());
    [Fact] void should_hand_the_code_of_the_control_room_to_its_registration() => _controlRooms.Received(1).Register("control-room-code", "https://tunnel.example.com", Arg.Any<CancellationToken>());
}
#endif
