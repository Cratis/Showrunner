// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Plane.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting.for_RevokeGrant.when_revoking_a_grant;

public class that_is_active : a_grant_command<RevokeGrant>
{
    ControlRoomRevokeGrantRequest _asked;

    void Establish() => GivenGrant(Issued());

    async Task Because()
    {
        _result = await _scenario.Execute(new RevokeGrant(GrantId, _environment, false, "the session ended", true));
        _asked = ControlRoomJson.Read<ControlRoomRevokeGrantRequest>(_requests.Single().Payload.ToArray());
    }

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_ask_the_environment_to_revoke_it() => _requests.Single().Operation.ShouldEqual(ControlRoomOperations.RevokeGrant);
    [Fact] void should_name_the_grant() => _asked.GrantId.ShouldEqual(GrantId);
    [Fact] void should_revoke_all_of_it() => _asked.WriteOnly.ShouldBeFalse();
    [Fact] async Task should_record_that_the_holder_ended() => await _scenario.ShouldHaveAppendedEvent<RevokeGrant, ControlRoomGrantRevoked>(GrantId, _ => _.Scope == "all" && _.RevokedBy == "holder");
}

public class for_write_only : a_grant_command<RevokeGrant>
{
    void Establish() => GivenGrant(Issued(new ControlRoomGrantedCapability("pods.logs"), new ControlRoomGrantedCapability("k8s.restart")));

    async Task Because() => _result = await _scenario.Execute(new RevokeGrant(GrantId, _environment, true, "no more writing", false));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();
    [Fact] void should_ask_for_write_only() => ControlRoomJson.Read<ControlRoomRevokeGrantRequest>(_requests.Single().Payload.ToArray()).WriteOnly.ShouldBeTrue();
    [Fact] async Task should_record_that_only_write_was_revoked() => await _scenario.ShouldHaveAppendedEvent<RevokeGrant, ControlRoomGrantRevoked>(GrantId, _ => _.Scope == "write" && _.RevokedBy == "plane");
}

public class that_was_already_revoked : a_grant_command<RevokeGrant>
{
    void Establish() => GivenGrant(Issued(), new ControlRoomGrantRevoked("all", "plane", "done"));

    async Task Because() => _result = await _scenario.Execute(new RevokeGrant(GrantId, _environment, false, "again", false));

    [Fact] void should_be_invalid() => _result.IsValid.ShouldBeFalse();
    [Fact] void should_ask_nothing() => _requests.ShouldBeEmpty();
}

public class that_is_not_known : a_grant_command<RevokeGrant>
{
    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new RevokeGrant("g-nobody", _environment, false, "why", false));

    [Fact] void should_be_invalid() => _result.IsValid.ShouldBeFalse();
}
#endif
