// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Revoking.for_RevokeEnvironment.when_revoking_an_environment;

public class an_enrolled_environment : a_control_room_command<RevokeEnvironment>
{
    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new RevokeEnvironment(_environment, "lost the bundle"));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] async Task should_record_that_it_was_revoked() => await _scenario.ShouldHaveAppendedEvent<RevokeEnvironment, ControlRoomEnvironmentRevoked>(_environment);
}
#endif
