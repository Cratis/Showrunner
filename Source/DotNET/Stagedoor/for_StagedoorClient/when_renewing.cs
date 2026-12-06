// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.Stagedoor.given;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorClient;

public class when_renewing : a_component
{
    EnrollmentOutcome _tooSoon;
    EnrollmentOutcome _due;
    StoredIdentity _before;
    StoredIdentity _after;
    EnrollmentOutcome _afterRevocation;

    async Task Because()
    {
        var code = await _authority.CreateEnrollment(_environment, StagedoorRole.Kernel, "operator");
        await _client.Enroll(code.Format());
        _before = (await _identities.Load())!;
        _tooSoon = await _client.RenewIfDue();
        _time.Advance(TimeSpan.FromDays(4));
        _due = await _client.RenewIfDue();
        _after = (await _identities.Load())!;
        _time.Advance(TimeSpan.FromDays(4));
        await _authority.Revoke(_environment);
        _afterRevocation = await _client.RenewIfDue();
    }

    [Fact] void should_not_renew_before_half_of_the_life() => _tooSoon.ShouldEqual(EnrollmentOutcome.NotDue);
    [Fact] void should_renew_when_due() => _due.ShouldEqual(EnrollmentOutcome.Enrolled);
    [Fact] void should_get_a_new_certificate() => _after.Certificate.SerialNumber.ShouldNotEqual(_before.Certificate.SerialNumber);
    [Fact] void should_keep_the_key_so_a_pin_of_it_stays_valid() => _after.Certificate.GetPublicKeyString().ShouldEqual(_before.Certificate.GetPublicKeyString());
    [Fact] void should_be_refused_once_revoked() => _afterRevocation.ShouldEqual(EnrollmentOutcome.Refused);
}
#endif
