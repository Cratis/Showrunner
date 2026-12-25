// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.when_claiming;

public class a_code_left_behind_when_another_was_redeemed : given.an_enrollment_ledger
{
    string? _answer;

    async Task Because()
    {
        await Enrollment(TimeSpan.FromHours(1));
        await Append(new ControlRoomEnrollmentRedeemed("fossekall.fedcba9876543210"));
        _answer = await _ledger.Claim(EnrollmentId, Secret, CancellationToken.None);
    }

    [Fact] void should_refuse_it() => _answer.ShouldBeNull();
}
#endif
