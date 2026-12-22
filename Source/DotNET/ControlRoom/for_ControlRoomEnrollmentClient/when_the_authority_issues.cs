// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_the_authority_issues : an_enrollment_authority
{
    ControlRoomCredentials? _redeemed;
    ControlRoomCredentials? _renewed;

    async Task Because()
    {
        _redeemed = await _client.Redeem(_code, CancellationToken.None);
        _renewed = await _client.Renew(_redeemed!, CancellationToken.None);
    }

    [Fact] void should_accept_the_redemption() => _redeemed!.Identity.ShouldEqual(Identity);
    [Fact] void should_accept_the_renewal() => _renewed!.Identity.ShouldEqual(Identity);
    [Fact] void should_renew_with_a_new_key() => _requestedKeys[1].ShouldNotEqual(_requestedKeys[0]);
}
#endif
