// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomPolicy;

public class when_asking_what_is_offered : Specification
{
    ControlRoomSpec _spec;
    ControlRoomPolicyRule _exact;
    ControlRoomPolicyRule _family;
    ControlRoomPolicyRule _notGrantable;
    ControlRoomPolicyRule _legacy;
    ControlRoomPolicyRule _unnamed;

    void Because()
    {
        _spec = new()
        {
            AllowedOperations = [ControlRoomOperations.Status],
            Capabilities =
            [
                new() { Capability = "chronicle.*", Holders = ["session"], MaximumMinutes = 30, WithHolder = false, Approval = true },
                new() { Capability = "chronicle.write", Holders = ["person"], MaximumMinutes = 10 },
                new() { Capability = "pods.*" },
                new() { Capability = "pods.exec", Grantable = false }
            ]
        };
        _exact = ControlRoomPolicy.RuleFor(_spec, "chronicle.write");
        _family = ControlRoomPolicy.RuleFor(_spec, "chronicle.read");
        _notGrantable = ControlRoomPolicy.RuleFor(_spec, "pods.exec");
        _legacy = ControlRoomPolicy.RuleFor(_spec, "env.status");
        _unnamed = ControlRoomPolicy.RuleFor(_spec, "vault.unseal");
    }

    [Fact] void should_let_the_exact_name_win_over_the_family() => _exact.Holders.ShouldContainOnly("person");
    [Fact] void should_apply_the_family_to_what_it_names() => _family.NeedsSecondApprover.ShouldBeTrue();
    [Fact] void should_carry_the_ceiling_of_the_rule() => _family.MaximumMinutes.ShouldEqual(30);
    [Fact] void should_not_offer_what_a_rule_takes_out_of_a_family() => _notGrantable.ShouldBeNull();
    [Fact] void should_offer_an_allowed_operation_as_the_capability_it_became() => _legacy.ShouldNotBeNull();
    [Fact] void should_offer_it_to_every_kind_of_holder() => _legacy.Holders.Count.ShouldEqual(3);
    [Fact] void should_not_offer_what_no_rule_names() => _unnamed.ShouldBeNull();
}
#endif
