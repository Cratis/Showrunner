// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_for_the_status : a_control_room_dispatcher
{
    TunnelFrame _answer;
    ControlRoomStatusAnswer _status;

    async Task Because()
    {
        _answer = await Handle(Request(ControlRoomOperations.Status));
        _status = ControlRoomJson.Read<ControlRoomStatusAnswer>(_answer.Payload);
    }

    [Fact] void should_answer() => _answer.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_be_the_last_frame_of_the_answer() => _answer.Final.ShouldBeTrue();
    [Fact] void should_report_the_workloads() => _status.Workloads.Count.ShouldEqual(1);
    [Fact] void should_report_the_version() => _status.Version.ShouldEqual("1.0");
    [Fact] void should_only_look_in_the_namespace_of_the_control_room() => _cluster.Received(1).ListWorkloads(Arg.Is<IEnumerable<string>>(_ => _.SequenceEqual(new[] { "shop" })), Arg.Any<CancellationToken>());
}
#endif
