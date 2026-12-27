// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Plane.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting.for_RunInGrant.when_running_under_a_grant;

public class a_read_of_a_log : a_grant_command<RunInGrant>
{
    ControlRoomRequest _request;

    void Establish()
    {
        GivenGrant(Issued());
        _answer = new ControlRoomAnswer(true, string.Empty, System.Text.Encoding.UTF8.GetBytes("{}"));
    }

    async Task Because()
    {
        _result = await _scenario.Execute(new RunInGrant(GrantId, _environment, ControlRoomOperations.PodsLogs, string.Empty, ControlRoomJson.ToText(new PodsLogsRequest("shop", "web-1")), "session-1"));
        _request = _requests.Single();
    }

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_name_the_grant_in_the_request() => _request.GrantId.ShouldEqual(GrantId);
    [Fact] void should_work_out_the_target() => _request.Target.ShouldEqual("shop/web-1");
    [Fact] void should_carry_the_person() => _request.Subject.ShouldEqual("an-operator");
    [Fact] void should_carry_the_session() => _request.Session.ShouldEqual("session-1");
    [Fact] async Task should_audit_it() => await _scenario.ShouldHaveAppendedEvent<RunInGrant, ControlRoomAccessAudited>(GrantId, _ => _.Succeeded && _.Operation == ControlRoomOperations.PodsLogs && _.Session == "session-1");
}

public class a_request_the_environment_refuses : a_grant_command<RunInGrant>
{
    void Establish()
    {
        GivenGrant(Issued());
        _answer = new ControlRoomAnswer(false, ControlRoomErrors.TargetNotGranted, default);
    }

    async Task Because() => _result = await _scenario.Execute(new RunInGrant(GrantId, _environment, ControlRoomOperations.PodsLogs, string.Empty, ControlRoomJson.ToText(new PodsLogsRequest("kube-system", "dns")), "session-1"));

    [Fact] async Task should_audit_the_refusal_too() => await _scenario.ShouldHaveAppendedEvent<RunInGrant, ControlRoomAccessAudited>(GrantId, _ => !_.Succeeded && _.ErrorCode == ControlRoomErrors.TargetNotGranted);
}

public class a_grant_that_was_revoked : a_grant_command<RunInGrant>
{
    void Establish() => GivenGrant(Issued(), new ControlRoomGrantRevoked("all", "environment", "deleted with kubectl"));

    async Task Because() => _result = await _scenario.Execute(new RunInGrant(GrantId, _environment, ControlRoomOperations.PodsList, "shop", "{}", "session-1"));

    [Fact] void should_be_invalid() => _result.IsValid.ShouldBeFalse();
    [Fact] void should_ask_nothing() => _requests.ShouldBeEmpty();
}
#endif
