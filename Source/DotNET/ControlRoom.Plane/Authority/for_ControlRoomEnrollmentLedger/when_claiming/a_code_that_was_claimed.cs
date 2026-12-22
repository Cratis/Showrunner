// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.when_claiming;

public class a_code_that_was_claimed : given.an_enrollment_ledger
{
    string? _first;
    string? _second;

    async Task Because()
    {
        await Enrollment(TimeSpan.FromHours(1));
        _first = await _ledger.Claim(EnrollmentId, Secret, CancellationToken.None);
        _second = await _ledger.Claim(EnrollmentId, Secret, CancellationToken.None);
    }

    [Fact] void should_enroll_the_first_time() => _first.ShouldEqual("fossekall");
    [Fact] void should_refuse_it_the_second_time() => _second.ShouldBeNull();
}
#endif
