// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.when_claiming;

public class an_expired_code : given.an_enrollment_ledger
{
    string? _environment;

    async Task Because()
    {
        await Enrollment(TimeSpan.FromHours(1));
        _time.Advance(TimeSpan.FromHours(2));
        _environment = await _ledger.Claim(EnrollmentId, Secret, CancellationToken.None);
    }

    [Fact] void should_refuse_it() => _environment.ShouldBeNull();
}
#endif
