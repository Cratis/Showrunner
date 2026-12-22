// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_the_authority_refuses : an_enrollment_authority
{
    ControlRoomCredentials? _refused;

    async Task Because()
    {
        _answer = _ => new(HttpStatusCode.Forbidden);
        _refused = await _client.Redeem(_code, CancellationToken.None);
        await _client.Redeem(_code, CancellationToken.None);
    }

    [Fact] void should_not_enroll() => _refused.ShouldBeNull();
    [Fact] void should_not_keep_the_key() => _requestedKeys[1].ShouldNotEqual(_requestedKeys[0]);
}
#endif
