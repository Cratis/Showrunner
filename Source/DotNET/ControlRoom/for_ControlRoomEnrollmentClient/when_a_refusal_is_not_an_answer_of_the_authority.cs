// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_a_refusal_is_not_an_answer_of_the_authority : an_enrollment_authority
{
    bool _keptAfterNoBody;
    bool _keptAfterHtml;
    bool _keptAfterNoOutcome;
    bool _keptAfterAnotherOutcome;
    bool _keptAfterOnlyAnOutcome;

    async Task Because()
    {
        _keptAfterNoBody = await KeepsKeyAfter("no body", HttpStatusCode.Forbidden, string.Empty);
        _keptAfterHtml = await KeepsKeyAfter("html", HttpStatusCode.Forbidden, "<html>Forbidden</html>");
        _keptAfterNoOutcome = await KeepsKeyAfter("no outcome", HttpStatusCode.BadRequest, "{}");
        _keptAfterAnotherOutcome = (await RedeemTwice("another outcome", () => Refusal(HttpStatusCode.BadRequest, "\"Rejected\""))).SameKey;
        _keptAfterOnlyAnOutcome = await KeepsKeyAfter("only an outcome", HttpStatusCode.Forbidden, "{\"outcome\":\"Rejected\"}");
    }

    [Fact] void should_keep_the_key_when_there_is_no_body() => _keptAfterNoBody.ShouldBeTrue();
    [Fact] void should_keep_the_key_when_the_body_is_html() => _keptAfterHtml.ShouldBeTrue();
    [Fact] void should_keep_the_key_when_there_is_no_outcome() => _keptAfterNoOutcome.ShouldBeTrue();
    [Fact] void should_keep_the_key_when_the_outcome_does_not_match_the_status() => _keptAfterAnotherOutcome.ShouldBeTrue();
    [Fact] void should_keep_the_key_when_there_is_only_an_outcome() => _keptAfterOnlyAnOutcome.ShouldBeTrue();

    async Task<bool> KeepsKeyAfter(string enrollmentId, HttpStatusCode status, string body) =>
        (await RedeemTwice(enrollmentId, () => new(status) { Content = new StringContent(body) })).SameKey;
}
#endif
