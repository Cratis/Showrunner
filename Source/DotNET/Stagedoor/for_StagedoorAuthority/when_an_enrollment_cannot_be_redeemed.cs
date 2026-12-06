// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.Codes;
using Cratis.Showrunner.Stagedoor.given;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorAuthority;

public class when_an_enrollment_cannot_be_redeemed : an_authority
{
    EnrollmentCode _code;
    Refusal _again;
    Refusal _wrongSecret;
    Refusal _unknown;
    Refusal _expired;
    Refusal _revoked;
    Refusal _weakKey;

    async Task Because()
    {
        _code = await _authority.CreateEnrollment(_environment, StagedoorRole.Kernel, "operator");
        _wrongSecret = (await _authority.Redeem(_code.EnrollmentId, "not-the-secret", NewKey(out _))).Refusal;
        _unknown = (await _authority.Redeem(Guid.NewGuid(), _code.Secret, NewKey(out _))).Refusal;

        using var rsa = RSA.Create(2048);
        _weakKey = (await _authority.Redeem(_code.EnrollmentId, _code.Secret, rsa.ExportSubjectPublicKeyInfo())).Refusal;

        await _authority.Redeem(_code.EnrollmentId, _code.Secret, NewKey(out _));
        _again = (await _authority.Redeem(_code.EnrollmentId, _code.Secret, NewKey(out _))).Refusal;

        var later = await _authority.CreateEnrollment(_environment, StagedoorRole.StageManager, "operator");
        _time.Advance(TimeSpan.FromDays(8));
        _expired = (await _authority.Redeem(later.EnrollmentId, later.Secret, NewKey(out _))).Refusal;

        var third = await _authority.CreateEnrollment(_environment, StagedoorRole.StageManager, "operator");
        await _authority.Revoke(_environment);
        _revoked = (await _authority.Redeem(third.EnrollmentId, third.Secret, NewKey(out _))).Refusal;
    }

    [Fact] void should_refuse_the_wrong_secret() => _wrongSecret.ShouldEqual(Refusal.WrongSecret);
    [Fact] void should_refuse_an_unknown_enrollment() => _unknown.ShouldEqual(Refusal.UnknownEnrollment);
    [Fact] void should_refuse_a_key_that_is_not_p256() => _weakKey.ShouldEqual(Refusal.UnacceptableKey);
    [Fact] void should_refuse_a_code_used_before() => _again.ShouldEqual(Refusal.AlreadyRedeemed);
    [Fact] void should_refuse_an_expired_enrollment() => _expired.ShouldEqual(Refusal.Expired);
    [Fact] void should_refuse_a_revoked_environment() => _revoked.ShouldEqual(Refusal.Revoked);
}
#endif
