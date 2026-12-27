// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_control_plane_and_the_environment_work_out_a_target : a_control_room_with_grants
{
    static readonly (string Operation, byte[] Payload)[] _requests =
    [
        (ControlRoomOperations.RestartDeployment, ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web"))),
        (ControlRoomOperations.ScaleDeployment, ControlRoomJson.Write(new ScaleDeploymentRequest("shop", "web", 3))),
        (ControlRoomOperations.DeleteEvictedPods, ControlRoomJson.Write(new DeleteEvictedPodsRequest("shop"))),
        (ControlRoomOperations.RunJob, ControlRoomJson.Write(new RunJobRequest("shop", "fix"))),
        (ControlRoomOperations.PodsList, ControlRoomJson.Write(new PodsListRequest("shop"))),
        (ControlRoomOperations.PodsLogs, ControlRoomJson.Write(new PodsLogsRequest("shop", "web-1"))),
        (ControlRoomOperations.K8sEvents, ControlRoomJson.Write(new K8sEventsRequest("shop"))),
        (ControlRoomOperations.Status, []),
        (ControlRoomOperations.Metrics, ControlRoomJson.Write(new MetricsRequest("shop")))
    ];

    List<string> _disagreed;
    string _resource;

    async Task Because()
    {
        // The environment is the judge: a request signed for the target the control plane worked out is the one it runs.
        _controlRoom.Spec.AllowedOperations = [.. ControlRoomOperations.Original];
        _disagreed = [];
        foreach (var (operation, payload) in _requests)
        {
            var target = ControlRoomTargets.Of(operation, payload);
            var answer = await Handle(Request(operation, target, payload, requestId: "t-" + operation));
            if (answer.ErrorCode == ControlRoomErrors.NoGrant || answer.ErrorCode == ControlRoomErrors.InvalidRequest)
            {
                _disagreed.Add(operation);
            }
        }

        _resource = ControlRoomTargets.Resource("shop/web@3");
    }

    [Fact] void should_agree_on_every_operation() => _disagreed.ShouldBeEmpty();
    [Fact] void should_check_a_scale_against_the_resource_without_the_replicas() => _resource.ShouldEqual("shop/web");
}
#endif
