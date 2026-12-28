// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomRedactor;

public class when_redacting_answers : Specification
{
    const string ConnectionString = "mongodb://admin:hunter2pass@mongo.shop.svc:27017/shop";
    const string Token = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.abcdefghijklmnop";
    ControlRoomRedaction _log;
    ControlRoomRedaction _json;
    ControlRoomRedaction _plain;
    ControlRoomRedaction _bearer;
    ControlRoomRedaction _key;
    ControlRoomRedaction _notJson;

    void Because()
    {
        _log = ControlRoomRedactor.Redact($"connecting to {ConnectionString} with token={Token} ok");
        _json = ControlRoomRedactor.RedactJson($$"""{"name":"Ada","email":"ada@example.com","nested":{"conn":"{{ConnectionString}}","note":"fine"},"items":[{"ssn":"123"}]}""", ["email", "ssn"]);
        _plain = ControlRoomRedactor.Redact("nothing to see here");
        _bearer = ControlRoomRedactor.Redact("Authorization: Bearer abc123.def456-ghi");
        _key = ControlRoomRedactor.Redact("-----BEGIN RSA PRIVATE KEY-----\nMIIBOgIBAAJBAK\n-----END RSA PRIVATE KEY-----");
        _notJson = ControlRoomRedactor.RedactJson($"plain {ConnectionString}", null);
    }

    [Fact] void should_mask_the_password_of_a_connection_string() => _log.Text.ShouldNotContain("hunter2pass");
    [Fact] void should_keep_the_rest_of_the_connection_string_readable() => _log.Text.ShouldContain("mongo.shop.svc");
    [Fact] void should_mask_a_token() => _log.Text.ShouldNotContain(Token);
    [Fact] void should_count_what_it_masked() => _log.Count.ShouldBeGreaterThanOrEqual(2);
    [Fact] void should_mask_a_connection_string_in_a_document() => _json.Text.ShouldNotContain("hunter2pass");
    [Fact] void should_mask_a_personal_data_field() => _json.Text.ShouldNotContain("ada@example.com");
    [Fact] void should_mask_a_personal_data_field_in_a_list() => _json.Text.ShouldNotContain("123");
    [Fact] void should_leave_other_fields_alone() => _json.Text.ShouldContain("Ada");
    [Fact] void should_leave_text_without_secrets_alone() => _plain.Text.ShouldEqual("nothing to see here");
    [Fact] void should_count_nothing_for_text_without_secrets() => _plain.Count.ShouldEqual(0);
    [Fact] void should_mask_a_bearer_token() => _bearer.Text.ShouldNotContain("abc123");
    [Fact] void should_mask_a_private_key() => _key.Text.ShouldNotContain("MIIBOg");
    [Fact] void should_redact_text_that_is_not_json_as_text() => _notJson.Text.ShouldNotContain("hunter2pass");
}
#endif
