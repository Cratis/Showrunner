// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using System.Text;
using System.Text.Json;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentEndpoints;

public class when_the_body_is_at_the_edge_of_what_is_accepted : enrollment_endpoints
{
    const int Limit = 16 * 1024;
    HttpStatusCode _atTheLimit;
    HttpStatusCode _overTheLimit;
    HttpStatusCode _otherCharset;

    async Task Because()
    {
        var body = JsonSerializer.Serialize(new { enrollmentId = "one", secret = "secret", csr = Convert.ToBase64String(Request()) });
        _atTheLimit = await Answer(new StringContent(body.PadRight(Limit), Encoding.UTF8, "application/json"));
        _overTheLimit = await Answer(new StringContent(body.PadRight(Limit + 1), Encoding.UTF8, "application/json"));
        _otherCharset = await Answer(new StringContent(body, Encoding.Unicode, "application/json"));
    }

    [Fact] void should_accept_a_body_at_the_limit() => _atTheLimit.ShouldEqual(HttpStatusCode.OK);
    [Fact] void should_refuse_a_body_over_the_limit() => _overTheLimit.ShouldEqual(HttpStatusCode.BadRequest);
    [Fact] void should_accept_another_charset() => _otherCharset.ShouldEqual(HttpStatusCode.OK);

    async Task<HttpStatusCode> Answer(HttpContent content)
    {
        using var response = await Post("/federation/enrollment/redeem", content);
        return response.StatusCode;
    }
}
#endif
