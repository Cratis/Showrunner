// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_to_run_a_job : a_control_room_dispatcher
{
    TunnelFrame _answer;
    TunnelFrame _notARemedy;

    void Establish()
    {
        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.RunJob];
        _cluster.RunJob("shop", "clear-queue", "r-1", Arg.Any<CancellationToken>()).Returns("clear-queue-remedy-ab12cd34");
        _cluster.RunJob("shop", "anything", Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((string)null);
    }

    async Task Because()
    {
        _answer = await Handle(Request(ControlRoomOperations.RunJob, "shop/clear-queue", ControlRoomJson.Write(new RunJobRequest("shop", "clear-queue"))));
        _notARemedy = await Handle(Request(ControlRoomOperations.RunJob, "shop/anything", ControlRoomJson.Write(new RunJobRequest("shop", "anything")), requestId: "r-2"));
    }

    [Fact] void should_answer_with_the_job_it_started() => System.Text.Encoding.UTF8.GetString(_answer.Payload).ShouldContain("clear-queue-remedy-ab12cd34");
    [Fact] void should_name_the_job_after_the_request_so_that_a_repeat_starts_no_second() => _cluster.Received(1).RunJob("shop", "clear-queue", "r-1", Arg.Any<CancellationToken>());
    [Fact] void should_fail_for_a_cron_job_that_is_not_marked_as_a_remedy() => _notARemedy.ErrorCode.ShouldEqual(ControlRoomErrors.Failed);
}
#endif
