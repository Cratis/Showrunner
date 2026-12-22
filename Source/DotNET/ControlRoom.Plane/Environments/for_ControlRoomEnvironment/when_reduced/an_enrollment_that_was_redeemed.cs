// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironment.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironment.when_reduced;

public class an_enrollment_that_was_redeemed : given.an_environment_read_model
{
    ControlRoomEnvironment _environment;

    async Task Because()
    {
        await Happened(new ControlRoomEnrollmentCreated("fossekall.1", "Fossekall", "hash", Start.AddDays(1)), new ControlRoomEnrollmentRedeemed("fossekall.1"), new ControlRoomCertificateIssued("ABC", Start.AddDays(1)));
        _environment = _scenario.Instance!;
    }

    [Fact] void should_be_enrolled() => _environment.State.ShouldEqual(ControlRoomEnvironmentState.Enrolled);
    [Fact] void should_say_when() => _environment.EnrolledAt.ShouldEqual(Start.AddMinutes(1));
    [Fact] void should_carry_its_certificate() => _environment.CertificateSerial.ShouldEqual("ABC");
    [Fact] void should_have_no_expiry_of_the_code_any_more() => _environment.EnrollmentExpiresAt.ShouldBeNull();
}
#endif
