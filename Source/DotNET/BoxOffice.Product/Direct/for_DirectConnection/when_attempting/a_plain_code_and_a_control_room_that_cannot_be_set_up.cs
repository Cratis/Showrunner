// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_plain_code_and_a_control_room_that_cannot_be_set_up : a_direct_connection
{
    DirectAttemptResult _plain;
    DirectAttemptResult _failing;

    async Task Because()
    {
        Redeems();
        Connects(DirectLinkHealth.Healthy);
        _plain = await _connection.Attempt(Code, null, CancellationToken.None);
        await _record.Reopened(CancellationToken.None);
        _controlRooms.Register(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("the cluster said no"));
        _failing = await _connection.Attempt(new ControlRoomEnrollmentBundle("kernel-code", "control-room-code").Format(), null, CancellationToken.None);
    }

    [Fact] void should_link_chronicle_from_a_plain_code() => _plain.ShouldEqual(DirectAttemptResult.Connected);
    [Fact] void should_not_set_up_a_control_room_for_a_plain_code() => _controlRooms.Received(1).Register(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    [Fact] void should_still_link_chronicle_when_the_control_room_cannot_be_set_up() => _failing.ShouldEqual(DirectAttemptResult.Connected);
}
#endif
