// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_a_refusal_is_not_an_answer_of_the_authority : an_enrollment_authority
{
    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "")]
    [InlineData(HttpStatusCode.Forbidden, "<html>Forbidden</html>")]
    [InlineData(HttpStatusCode.BadRequest, "{}")]
    [InlineData(HttpStatusCode.BadRequest, "{\"outcome\":\"Rejected\"}")]
    async Task should_keep_the_key(HttpStatusCode status, string body)
    {
        _answer = _ => new(status) { Content = new StringContent(body) };
        await _client.Redeem(_code, CancellationToken.None);
        await _client.Redeem(_code, CancellationToken.None);

        _requestedKeys[1].ShouldEqual(_requestedKeys[0]);
    }
}
#endif
