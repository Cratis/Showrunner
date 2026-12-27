// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomPolicy;

public class when_admitting_a_grant : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
    ControlRoomSpec _spec;
    string _inside;
    string _tooLong;
    string _withHolderNotAllowed;
    string _wrongHolder;
    string _agentWrites;
    string _noApprover;
    string _selfApproved;
    string _approved;
    string _full;
    string _agentsOff;
    string _unknownCapability;
    string _noCapabilities;
    string _familyWithoutRule;

    ControlRoomGrantDefinition Grant(string holder = "session", DateTimeOffset? end = null, string issuedBy = "person", string approvedBy = "", params ControlRoomGrantedCapability[] capabilities) =>
        new("g", string.Empty, holder, "s-1", "claude-code", "person", capabilities.Length == 0 ? [new("pods.logs")] : capabilities, end ?? _now.AddMinutes(20), _now, issuedBy, approvedBy, "why");

    void Because()
    {
        _spec = new()
        {
            Capabilities =
            [
                new() { Capability = "pods.*", Holders = ["session", "person"], MaximumMinutes = 60, WithHolder = false },
                new() { Capability = "chronicle.write", Holders = ["session"], Approval = true },
                new() { Capability = "chronicle.read" }
            ]
        };
        _inside = ControlRoomPolicy.Admit(_spec, Grant(), 0, _now);
        _tooLong = ControlRoomPolicy.Admit(_spec, Grant(end: _now.AddMinutes(61)), 0, _now);
        _withHolderNotAllowed = ControlRoomPolicy.Admit(_spec, new ControlRoomGrantDefinition("g", string.Empty, "session", "s-1", "a", "p", [new("pods.logs")], null, _now, "p", string.Empty, "why"), 0, _now);
        _wrongHolder = ControlRoomPolicy.Admit(_spec, Grant("journey"), 0, _now);
        _agentWrites = ControlRoomPolicy.Admit(_spec, Grant(issuedBy: "claude-code", capabilities: new ControlRoomGrantedCapability("chronicle.write")), 0, _now);
        _noApprover = ControlRoomPolicy.Admit(_spec, Grant(end: _now.AddHours(10), capabilities: new ControlRoomGrantedCapability("chronicle.write")), 0, _now);
        _selfApproved = ControlRoomPolicy.Admit(_spec, Grant(end: _now.AddHours(10), approvedBy: "person", capabilities: new ControlRoomGrantedCapability("chronicle.write")), 0, _now);
        _approved = ControlRoomPolicy.Admit(_spec, Grant(end: _now.AddHours(10), approvedBy: "another", capabilities: new ControlRoomGrantedCapability("chronicle.write")), 0, _now);
        _spec.MaximumActiveGrants = 2;
        _full = ControlRoomPolicy.Admit(_spec, Grant(), 2, _now);
        _spec.MaximumActiveGrants = 0;
        _spec.AgentSessions = false;
        _agentsOff = ControlRoomPolicy.Admit(_spec, Grant(), 0, _now);
        _spec.AgentSessions = true;
        _unknownCapability = ControlRoomPolicy.Admit(_spec, Grant(capabilities: new ControlRoomGrantedCapability("pods.fly")), 0, _now);
        _noCapabilities = ControlRoomPolicy.Admit(_spec, Grant() with { Capabilities = [] }, 0, _now);
        _familyWithoutRule = ControlRoomPolicy.Admit(_spec, Grant(capabilities: new ControlRoomGrantedCapability("mongo.*")), 0, _now);
    }

    [Fact] void should_accept_a_grant_inside_the_policy() => _inside.ShouldEqual(string.Empty);
    [Fact] void should_refuse_a_grant_longer_than_allowed() => _tooLong.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_grant_with_the_holder_when_that_is_not_allowed() => _withHolderNotAllowed.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_kind_of_holder_the_rule_does_not_name() => _wrongHolder.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_write_that_the_agent_issued() => _agentWrites.ShouldEqual(ControlRoomErrors.WriteNeedsPerson);
    [Fact] void should_ask_for_a_second_person_where_the_policy_does() => _noApprover.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_not_take_the_issuer_as_the_second_person() => _selfApproved.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_accept_a_write_that_a_second_person_approved() => _approved.ShouldEqual(string.Empty);
    [Fact] void should_refuse_more_active_grants_than_allowed() => _full.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_an_agent_when_agent_sessions_are_off() => _agentsOff.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_capability_that_does_not_exist() => _unknownCapability.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_grant_that_gives_nothing() => _noCapabilities.ShouldEqual(ControlRoomErrors.InvalidRequest);
    [Fact] void should_refuse_a_family_when_one_of_its_members_is_not_offered() => _familyWithoutRule.ShouldEqual(ControlRoomErrors.PolicyDenied);
}
#endif
