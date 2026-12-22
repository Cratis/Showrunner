// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironment.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironment.when_reduced;

public class an_environment_that_was_enrolled_again : given.an_environment_read_model
{
    ControlRoomEnvironment _environment;

    async Task Because()
    {
        await Happened(new ControlRoomEnrollmentCreated("fossekall.1", "Fossekall", "hash", Start.AddDays(1)), new ControlRoomEnrollmentRedeemed("fossekall.1"), new ControlRoomEnvironmentRevoked("lost the bundle"), new ControlRoomEnrollmentCreated("fossekall.2", "Fossekall", "hash", Start.AddDays(2)));
        _environment = _scenario.Instance!;
    }

    [Fact] void should_be_pending_again() => _environment.State.ShouldEqual(ControlRoomEnvironmentState.Pending);
    [Fact] void should_forget_the_revocation() => _environment.RevokedReason.ShouldBeEmpty();
}
#endif
