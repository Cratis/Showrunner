// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text;
using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentCode;

public class when_reading_a_code : Specification
{
    bool _read;
    ControlRoomEnrollmentCode _code;
    bool _insecureRead;
    bool _wrongPrefixRead;

    static string Format(string endpoint)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string> { ["e"] = endpoint, ["f"] = "AB12", ["i"] = "id", ["s"] = "secret" });
        return "cfe1." + Convert.ToBase64String(json).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    void Because()
    {
        _read = ControlRoomEnrollmentCode.TryParse(Format("https://link.example.com:35000"), out _code);
        _insecureRead = ControlRoomEnrollmentCode.TryParse(Format("http://link.example.com"), out _);
        _wrongPrefixRead = ControlRoomEnrollmentCode.TryParse(Convert.ToBase64String(Encoding.UTF8.GetBytes("{}")), out _);
    }

    [Fact] void should_read_it() => _read.ShouldBeTrue();
    [Fact] void should_find_the_endpoint() => _code.Endpoint.ShouldEqual("https://link.example.com:35000");
    [Fact] void should_lower_case_the_fingerprint() => _code.AuthorityFingerprint.ShouldEqual("ab12");
    [Fact] void should_not_show_the_secret() => _code.ToString().ShouldNotContain("secret");
    [Fact] void should_refuse_an_endpoint_that_is_not_https() => _insecureRead.ShouldBeFalse();
    [Fact] void should_refuse_what_is_not_a_code() => _wrongPrefixRead.ShouldBeFalse();
}
#endif
