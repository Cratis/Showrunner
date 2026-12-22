// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentEndpoints;

public class when_the_enrollment_client_enrolls : enrollment_endpoints
{
    ControlRoomCredentials? _redeemed;
    ControlRoomCredentials? _renewed;

    async Task Because()
    {
        _redeemed = await _client.Redeem(_code, CancellationToken.None);
        _renewed = _redeemed is null ? null : await _client.Renew(_redeemed, CancellationToken.None);
    }

    [Fact] void should_redeem_the_code() => (_redeemed?.Identity).ShouldEqual(Identity);
    [Fact] void should_get_a_certificate() => _redeemed.ShouldNotBeNull();
    [Fact] void should_renew_the_certificate() => _renewed.ShouldNotBeNull();
}
#endif
