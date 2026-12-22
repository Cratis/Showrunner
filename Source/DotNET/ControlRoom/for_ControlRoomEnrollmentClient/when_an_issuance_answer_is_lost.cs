// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_an_issuance_answer_is_lost : an_enrollment_authority
{
    ControlRoomCredentials? _lostRedemption;
    ControlRoomCredentials? _redeemed;
    ControlRoomCredentials? _lostRenewal;
    ControlRoomCredentials? _renewed;

    async Task Because()
    {
        _answer = _ => throw new HttpRequestException("The connection was lost.");
        _lostRedemption = await _client.Redeem(_code, CancellationToken.None);
        _answer = Complete;
        _redeemed = await _client.Redeem(_code, CancellationToken.None);

        _answer = _ => new(HttpStatusCode.ServiceUnavailable);
        _lostRenewal = await _client.Renew(_redeemed!, CancellationToken.None);
        _answer = Complete;
        _renewed = await _client.Renew(_redeemed!, CancellationToken.None);
    }

    [Fact] void should_not_enroll_without_an_answer() => _lostRedemption.ShouldBeNull();
    [Fact] void should_not_renew_without_an_answer() => _lostRenewal.ShouldBeNull();
    [Fact] void should_enroll_with_the_same_key_when_retried() => _requestedKeys[1].ShouldEqual(_requestedKeys[0]);
    [Fact] void should_renew_with_the_same_key_when_retried() => _requestedKeys[3].ShouldEqual(_requestedKeys[2]);
    [Fact] void should_recover_the_enrollment() => _redeemed.ShouldNotBeNull();
    [Fact] void should_recover_the_renewal() => _renewed.ShouldNotBeNull();
}
#endif
