// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_asked_for_the_metrics : a_control_room_dispatcher
{
    TunnelFrame _answer;
    ControlRoomMetricsAnswer _metrics;

    void Establish()
    {
        _controlRoom.Spec.AllowedOperations = [ControlRoomOperations.Metrics];
        _cluster.ListPodUsage(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>()).Returns(Enumerable.Range(0, 250).Select(index => new ControlRoomPodUsage("shop", "pod-" + index, index, 1000)).ToList());
    }

    async Task Because()
    {
        _answer = await Handle(Request(ControlRoomOperations.Metrics, string.Empty, ControlRoomJson.Write(new MetricsRequest(string.Empty))));
        _metrics = ControlRoomJson.Read<ControlRoomMetricsAnswer>(_answer.Payload);
    }

    [Fact] void should_answer() => _answer.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_bound_the_answer() => _metrics.Pods.Count.ShouldEqual(MetricsRequest.MaximumPods);
    [Fact] void should_say_that_it_cut_the_answer() => _metrics.Truncated.ShouldBeTrue();
    [Fact] void should_give_the_heaviest_pods_first() => _metrics.Pods[0].Name.ShouldEqual("pod-249");
}
#endif
