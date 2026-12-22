// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_the_authority_refuses : an_enrollment_authority
{
    ControlRoomCredentials? _refused;

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "\"Rejected\"")]
    [InlineData(HttpStatusCode.BadRequest, "\"InvalidRequest\"")]
    [InlineData(HttpStatusCode.Forbidden, "1")]
    [InlineData(HttpStatusCode.BadRequest, "2")]
    async Task should_not_enroll_and_not_keep_the_key(HttpStatusCode status, string outcome)
    {
        _answer = _ => Refusal(status, outcome);
        _refused = await _client.Redeem(_code, CancellationToken.None);
        await _client.Redeem(_code, CancellationToken.None);

        _refused.ShouldBeNull();
        _requestedKeys[1].ShouldNotEqual(_requestedKeys[0]);
    }
}
#endif
