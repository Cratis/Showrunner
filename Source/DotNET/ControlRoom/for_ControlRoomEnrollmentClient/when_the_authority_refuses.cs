// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_the_authority_refuses : an_enrollment_authority
{
    (ControlRoomCredentials? First, bool SameKey) _rejectedByName;
    (ControlRoomCredentials? First, bool SameKey) _invalidByName;
    (ControlRoomCredentials? First, bool SameKey) _rejectedByNumber;
    (ControlRoomCredentials? First, bool SameKey) _invalidByNumber;
    string _reason;

    async Task Because()
    {
        _rejectedByName = await RedeemTwice("rejected by name", () => Refusal(HttpStatusCode.Forbidden, "\"Rejected\""));
        _invalidByName = await RedeemTwice("invalid by name", () => Refusal(HttpStatusCode.BadRequest, "\"InvalidRequest\""));
        _rejectedByNumber = await RedeemTwice("rejected by number", () => Refusal(HttpStatusCode.Forbidden, "1"));
        _invalidByNumber = await RedeemTwice("invalid by number", () => Refusal(HttpStatusCode.BadRequest, "2"));
        _reason = _client.LastFailure;
    }

    [Fact] void should_say_why_it_failed() => _reason.ShouldContain("refused");
    [Fact] void should_not_enroll_or_keep_the_key_when_rejected_by_name() => _rejectedByName.ShouldEqual((null, false));
    [Fact] void should_not_enroll_or_keep_the_key_when_invalid_by_name() => _invalidByName.ShouldEqual((null, false));
    [Fact] void should_not_enroll_or_keep_the_key_when_rejected_by_number() => _rejectedByNumber.ShouldEqual((null, false));
    [Fact] void should_not_enroll_or_keep_the_key_when_invalid_by_number() => _invalidByNumber.ShouldEqual((null, false));
}
#endif
