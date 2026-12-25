// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_for_the_open_findings : a_control_room_dispatcher
{
    ControlRoomFindingsAnswer _findings;

    void Establish()
    {
        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.Findings];
        _cluster.ListOpenFindings(Arg.Any<CancellationToken>()).Returns(
        [
            new ControlRoomFinding("a", "Warning", _now.AddHours(-2)),
            new ControlRoomFinding("b", "Critical", _now.AddHours(-1)),
            new ControlRoomFinding("c", "Warning", _now.AddHours(-3))
        ]);
    }

    async Task Because() => _findings = ControlRoomJson.Read<ControlRoomFindingsAnswer>((await Handle(Request(ControlRoomOperations.Findings))).Payload);

    [Fact] void should_report_them_all() => _findings.Findings.Count.ShouldEqual(3);
    [Fact] void should_put_the_critical_one_first_and_then_the_oldest() => _findings.Findings.Select(_ => _.Key).ShouldEqualInOrder("b", "c", "a");
    [Fact] void should_not_say_it_cut_the_list() => _findings.Truncated.ShouldBeFalse();
}
#endif
