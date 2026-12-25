// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomEnrollmentLedger.when_claiming;

public class a_code_that_a_newer_code_replaced : given.an_enrollment_ledger
{
    const string Newer = "fossekall.fedcba9876543210";
    string? _older;
    string? _newer;

    async Task Because()
    {
        await Enrollment(TimeSpan.FromHours(1));
        await Append(new ControlRoomEnrollmentCreated(Newer, "Fossekall", ControlRoomSecrets.Hash("another-secret"), _time.GetUtcNow() + TimeSpan.FromHours(1)));
        _older = await _ledger.Claim(EnrollmentId, Secret, CancellationToken.None);
        _newer = await _ledger.Claim(Newer, "another-secret", CancellationToken.None);
    }

    [Fact] void should_refuse_the_older_code() => _older.ShouldBeNull();
    [Fact] void should_enroll_with_the_newer_code() => _newer.ShouldEqual("fossekall");
}
#endif
