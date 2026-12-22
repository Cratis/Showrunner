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
    HttpStatusCode _atTheLimitWithoutLength;
    HttpStatusCode _overTheLimitWithoutLength;
    HttpStatusCode _otherCharset;
    bool _bodyIsRestored;

    async Task Because()
    {
        var body = JsonSerializer.Serialize(new { enrollmentId = "one", secret = "secret", csr = Convert.ToBase64String(Request()) });
        _atTheLimit = await Answer(new StringContent(body.PadRight(Limit), Encoding.UTF8, "application/json"));
        _overTheLimit = await Answer(new StringContent(body.PadRight(Limit + 1), Encoding.UTF8, "application/json"));
        _atTheLimitWithoutLength = await Answer(new content_without_length(body.PadRight(Limit)));
        _overTheLimitWithoutLength = await Answer(new content_without_length(body.PadRight(Limit + 1)));
        _otherCharset = await Answer(new StringContent(body, Encoding.Unicode, "application/json"));
        _bodyIsRestored = await _bodyAfterLastRequest.Task;
    }

    [Fact] void should_accept_a_body_at_the_limit() => _atTheLimit.ShouldEqual(HttpStatusCode.OK);
    [Fact] void should_refuse_a_body_over_the_limit() => _overTheLimit.ShouldEqual(HttpStatusCode.BadRequest);
    [Fact] void should_accept_a_body_at_the_limit_without_a_length() => _atTheLimitWithoutLength.ShouldEqual(HttpStatusCode.OK);
    [Fact] void should_refuse_a_body_over_the_limit_without_a_length() => _overTheLimitWithoutLength.ShouldEqual(HttpStatusCode.BadRequest);
    [Fact] void should_leave_the_request_with_its_own_body() => _bodyIsRestored.ShouldBeTrue();
    [Fact] void should_accept_another_charset() => _otherCharset.ShouldEqual(HttpStatusCode.OK);

    async Task<HttpStatusCode> Answer(HttpContent content)
    {
        using var response = await Post("/federation/enrollment/redeem", content);
        return response.StatusCode;
    }

    sealed class content_without_length : HttpContent
    {
        readonly byte[] _bytes;

        public content_without_length(string body)
        {
            _bytes = Encoding.UTF8.GetBytes(body);
            Headers.ContentType = new("application/json");
        }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(_bytes).AsTask();

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
#endif
