// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Cratis.Showrunner.ControlRoom.Host.given;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomEnrollmentEndpoints;

public class when_the_body_is_not_accepted : enrollment_endpoints
{
    const string Redeem = "/federation/enrollment/redeem";
    (HttpStatusCode Status, int Outcome) _tooLargeWithLength;
    (HttpStatusCode Status, int Outcome) _tooLargeWithoutLength;
    (HttpStatusCode Status, int Outcome) _notJson;

    async Task Because()
    {
        // Valid apart from the size, so only the limit can refuse it.
        var body = new { enrollmentId = "one", secret = "secret", csr = Convert.ToBase64String(Request()), padding = new string('x', 16 * 1024) };
        _tooLargeWithLength = await Answer(new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));
        _tooLargeWithoutLength = await Answer(JsonContent.Create(body));
        _notJson = await Answer(new StringContent(JsonSerializer.Serialize(new { body.enrollmentId, body.secret, body.csr }), Encoding.UTF8, "text/plain"));
    }

    [Fact] void should_refuse_a_large_body_with_a_length() => _tooLargeWithLength.ShouldEqual((HttpStatusCode.BadRequest, 2));
    [Fact] void should_refuse_a_large_body_without_a_length() => _tooLargeWithoutLength.ShouldEqual((HttpStatusCode.BadRequest, 2));
    [Fact] void should_refuse_a_body_that_is_not_json() => _notJson.ShouldEqual((HttpStatusCode.BadRequest, 2));
    [Fact] void should_not_spend_the_code() => _enrollments.DidNotReceive().Claim(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    async Task<(HttpStatusCode Status, int Outcome)> Answer(HttpContent content)
    {
        using var response = await Post(Redeem, content);
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, answer.RootElement.GetProperty("outcome").GetInt32());
    }
}
#endif
