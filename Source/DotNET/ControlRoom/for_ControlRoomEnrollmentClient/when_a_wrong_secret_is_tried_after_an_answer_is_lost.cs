// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_a_wrong_secret_is_tried_after_an_answer_is_lost : an_enrollment_authority
{
    async Task Because()
    {
        _answer = _ => throw new HttpRequestException("The connection was lost.");
        await _client.Redeem(_code, CancellationToken.None);
        _answer = _ => Refusal(HttpStatusCode.Forbidden, "\"Rejected\"");
        await _client.Redeem(_code with { Secret = "wrong" }, CancellationToken.None);
        _answer = Complete;
        await _client.Redeem(_code, CancellationToken.None);
    }

    [Fact] void should_use_another_key_for_the_wrong_secret() => _requestedKeys[1].ShouldNotEqual(_requestedKeys[0]);
    [Fact] void should_still_have_the_key_of_the_lost_answer() => _requestedKeys[2].ShouldEqual(_requestedKeys[0]);
}
#endif
