// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.when_claiming;

public class a_code_for_a_revoked_environment : given.an_enrollment_ledger
{
    string? _environment;

    async Task Because()
    {
        await Enrollment(TimeSpan.FromHours(1));
        await Append(new ControlRoomEnvironmentRevoked("lost"));
        _environment = await _ledger.Claim(EnrollmentId, Secret, CancellationToken.None);
    }

    [Fact] void should_refuse_it() => _environment.ShouldBeNull();
}
#endif
