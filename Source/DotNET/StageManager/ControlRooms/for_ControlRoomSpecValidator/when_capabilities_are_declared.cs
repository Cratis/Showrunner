// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomSpecValidator;

public class when_capabilities_are_declared : Specification
{
    string _fine;
    string _unknown;
    string _holder;
    string _negative;
    string _active;

    string Problem(Action<ControlRoomSpec> change)
    {
        var controlRoom = new ControlRoom { Metadata = new() { Name = "direct", NamespaceProperty = "shop" }, Spec = new() };
        change(controlRoom.Spec);
        return ControlRoomSpecValidator.Problem(controlRoom, new ControlRoomOptions(true));
    }

    void Because()
    {
        _fine = Problem(_ => _.Capabilities = [new() { Capability = "chronicle.*", Holders = ["session"], MaximumMinutes = 30 }]);
        _unknown = Problem(_ => _.Capabilities = [new() { Capability = "chronicle.explode" }]);
        _holder = Problem(_ => _.Capabilities = [new() { Capability = "pods.logs", Holders = ["robot"] }]);
        _negative = Problem(_ => _.Capabilities = [new() { Capability = "pods.logs", MaximumMinutes = -1 }]);
        _active = Problem(_ => _.MaximumActiveGrants = -1);
    }

    [Fact] void should_accept_a_family() => _fine.ShouldBeNull();
    [Fact] void should_refuse_a_capability_that_does_not_exist() => _unknown.ShouldContain("not a capability");
    [Fact] void should_refuse_a_holder_that_is_not_a_kind() => _holder.ShouldContain("kind of holder");
    [Fact] void should_refuse_a_negative_length() => _negative.ShouldContain("negative");
    [Fact] void should_refuse_a_negative_ceiling_of_grants() => _active.ShouldContain("negative");
}
#endif
