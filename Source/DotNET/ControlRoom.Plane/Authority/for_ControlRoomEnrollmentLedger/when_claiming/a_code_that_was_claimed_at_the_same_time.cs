// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.when_claiming;

public class a_code_that_was_claimed_at_the_same_time : given.an_enrollment_ledger
{
    string?[] _answers;

    async Task Because()
    {
        await Enrollment(TimeSpan.FromHours(1));
        _answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _ledger.Claim(EnrollmentId, Secret, CancellationToken.None)));
    }

    [Fact] void should_enroll_exactly_one_of_them() => _answers.Count(_ => _ is not null).ShouldEqual(1);
}
#endif
