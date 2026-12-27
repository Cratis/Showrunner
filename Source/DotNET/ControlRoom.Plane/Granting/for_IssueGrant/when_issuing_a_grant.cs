// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using System.Security.Claims;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Plane.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting.for_IssueGrant.when_issuing_a_grant;

public class by_a_person_for_reading : a_grant_command<IssueGrant>
{
    ControlRoomRequest _request;
    ControlRoomPutGrant _put;
    ControlRoomGrantDefinition _signed;

    void Establish() => Given(Created, Redeemed);

    async Task Because()
    {
        _result = await _scenario.Execute(new IssueGrant(GrantId, _environment, "session", "session-1", "claude-code", Logs, null, "investigating", string.Empty));
        _request = _requests.Single();
        _put = ControlRoomJson.Read<ControlRoomPutGrant>(_request.Payload.ToArray());
        _signed = ControlRoomGrants.VerifyDefinition(_put.SignedGrant, _signing, "spiffe://environment");
    }

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_ask_the_environment_to_store_it() => _request.Operation.ShouldEqual(ControlRoomOperations.PutGrant);
    [Fact] void should_name_the_grant_as_the_target() => _request.Target.ShouldEqual(GrantId);
    [Fact] void should_sign_it_for_that_environment() => _signed.Id.ShouldEqual(GrantId);
    [Fact] void should_bind_it_to_its_holder() => (_signed.HolderKind, _signed.HolderId).ShouldEqual(("session", "session-1"));
    [Fact] void should_name_the_person_who_decided() => _signed.IssuedBy.ShouldEqual("an-operator");
    [Fact] void should_last_as_long_as_the_holder() => _signed.NotAfter.ShouldBeNull();
    [Fact] async Task should_record_it_as_issued() => await _scenario.ShouldHaveAppendedEvent<IssueGrant, ControlRoomGrantIssued>(GrantId, _ => _.WithHolder && _.HolderId == "session-1");
}

public class by_an_agent_for_writing : a_grant_command<IssueGrant>
{
    protected override ClaimsPrincipal Principal => new(new ClaimsIdentity([new Claim("sub", "an-operator"), new Claim("act", "claude-code"), new Claim(ClaimTypes.Role, Operators.Role)], "Specifications"));

    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new IssueGrant(GrantId, _environment, "session", "session-1", "claude-code", Restart, null, "restart it", string.Empty));

    [Fact] void should_ask_the_environment_nothing() => _requests.ShouldBeEmpty();
    [Fact] async Task should_record_that_it_was_refused_because_a_write_needs_a_person() => await _scenario.ShouldHaveAppendedEvent<IssueGrant, ControlRoomGrantRefused>(GrantId, _ => _.ErrorCode == ControlRoomErrors.WriteNeedsPerson && _.Actor == "claude-code");
}

public class by_an_agent_for_reading : a_grant_command<IssueGrant>
{
    protected override ClaimsPrincipal Principal => new(new ClaimsIdentity([new Claim("sub", "an-operator"), new Claim("act", "claude-code"), new Claim(ClaimTypes.Role, Operators.Role)], "Specifications"));

    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new IssueGrant(GrantId, _environment, "session", "session-1", string.Empty, Logs, null, "read logs", string.Empty));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] async Task should_record_the_agent_from_the_token_and_not_from_what_was_said() => await _scenario.ShouldHaveAppendedEvent<IssueGrant, ControlRoomGrantIssued>(GrantId, _ => _.Actor == "claude-code");
}

public class that_the_environment_refuses : a_grant_command<IssueGrant>
{
    void Establish()
    {
        Given(Created, Redeemed);
        _answer = new ControlRoomAnswer(false, ControlRoomErrors.PolicyDenied, default);
    }

    async Task Because() => _result = await _scenario.Execute(new IssueGrant(GrantId, _environment, "session", "session-1", "claude-code", Logs, DateTimeOffset.UtcNow.AddDays(9), "too long", string.Empty));

    [Fact] async Task should_record_why_it_was_refused() => await _scenario.ShouldHaveAppendedEvent<IssueGrant, ControlRoomGrantRefused>(GrantId, _ => _.ErrorCode == ControlRoomErrors.PolicyDenied);
}

public class for_an_environment_that_is_not_connected : a_grant_command<IssueGrant>
{
    void Establish()
    {
        Given(Created, Redeemed);
        _sessions.Get(_environment).Returns((ControlRoomSessionInfo)null);
    }

    async Task Because() => _result = await _scenario.Execute(new IssueGrant(GrantId, _environment, "session", "session-1", "claude-code", Logs, null, "investigating", string.Empty));

    [Fact] void should_ask_nothing() => _requests.ShouldBeEmpty();
    [Fact] async Task should_record_that_it_was_refused() => await _scenario.ShouldHaveAppendedEvent<IssueGrant, ControlRoomGrantRefused>(GrantId, _ => _.ErrorCode == "not-connected");
}

public class with_something_that_is_not_valid : a_grant_command<IssueGrant>
{
    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new IssueGrant("Not A Valid Id", _environment, "robot", string.Empty, string.Empty, [new("pods.fly")], null, string.Empty, string.Empty));

    [Fact] void should_be_invalid() => _result.IsValid.ShouldBeFalse();
    [Fact] void should_ask_nothing() => _requests.ShouldBeEmpty();
}
#endif
