// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_describing_the_environment : a_control_room_with_grants
{
    ControlRoomDescription _description;
    ControlRoomDescription _withoutTools;
    ControlRoomDescription _withTools;
    TunnelFrame _frame;

    async Task Because()
    {
        _cluster.ListProductions(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>()).Returns(["shop/shop"]);
        _controlRoom.Spec.AllowedOperations = [];
        _controlRoom.Spec.Capabilities = [new() { Capability = "pods.list" }, new() { Capability = "pods.logs" }, new() { Capability = "k8s.restart" }, new() { Capability = "chronicle.*" }];
        _frame = await Handle(GrantRequest(ControlRoomOperations.Describe));
        _description = ControlRoomJson.Read<ControlRoomDescription>(_frame.Payload);

        _toolRunner.Available.Returns(false);
        _withoutTools = _description;
        _toolRunner.Available.Returns(true);
        _withTools = ControlRoomJson.Read<ControlRoomDescription>((await Handle(GrantRequest(ControlRoomOperations.Describe, requestId: "r-2"))).Payload);
    }

    IEnumerable<string> Names(ControlRoomDescription description) => description.Read.Concat(description.Write).Select(_ => _.Name);

    [Fact] void should_answer() => _frame.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_say_which_revision_of_the_contract_it_speaks() => _description.Revision.ShouldEqual(ControlRoomContract.Revision);
    [Fact] void should_list_what_the_policy_allows_for_reading() => _withoutTools.Read.Select(_ => _.Name).ShouldContainOnly("pods.list", "pods.logs");
    [Fact] void should_list_what_the_policy_allows_for_writing() => _withoutTools.Write.Select(_ => _.Name).ShouldContainOnly("k8s.restart");
    [Fact] void should_not_list_what_the_policy_does_not_name() => Names(_withoutTools).ShouldNotContain("env.status");
    [Fact] void should_not_list_a_tool_capability_when_it_has_no_tool_pods() => Names(_withoutTools).ShouldNotContain("chronicle.read");
    [Fact] void should_list_a_tool_capability_when_it_has_tool_pods() => Names(_withTools).ShouldContain("chronicle.write");
    [Fact] void should_give_the_schema_of_a_request() => _withoutTools.Read.Single(_ => _.Name == "pods.logs").RequestSchema.ShouldContain("tailLines");
    [Fact] void should_say_what_a_holder_can_reach() => _description.Reach.Productions.ShouldContainOnly("shop/shop");
}
#endif
