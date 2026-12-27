// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Works out what an operation acts on from its payload. The proof of a request is signed for that target, so the control plane and the environment must work it out the same way.
/// </summary>
public static class ControlRoomTargets
{
    /// <summary>
    /// Gets the target a request for an operation is signed for.
    /// </summary>
    /// <param name="operation">The operation of <see cref="ControlRoomOperations"/>.</param>
    /// <param name="payload">The JSON payload of the request.</param>
    /// <returns>The target, or null when the payload is not one the operation takes.</returns>
    public static string? Of(string operation, byte[] payload)
    {
        switch (operation)
        {
            case ControlRoomOperations.RestartDeployment:
                return ControlRoomJson.Read<RestartDeploymentRequest>(payload) is { } restart ? restart.Namespace + "/" + restart.Name : null;

            case ControlRoomOperations.ScaleDeployment:
                return ControlRoomJson.Read<ScaleDeploymentRequest>(payload)?.Target();

            case ControlRoomOperations.DeleteEvictedPods:
                return ControlRoomJson.Read<DeleteEvictedPodsRequest>(payload)?.Namespace;

            case ControlRoomOperations.RunJob:
                return ControlRoomJson.Read<RunJobRequest>(payload) is { } job ? job.Namespace + "/" + job.CronJob : null;

            case ControlRoomOperations.Metrics:
                return (ControlRoomJson.Read<MetricsRequest>(payload) ?? new MetricsRequest(string.Empty)).Namespace ?? string.Empty;

            case ControlRoomOperations.PodsList:
                return (ControlRoomJson.Read<PodsListRequest>(payload) ?? new PodsListRequest(string.Empty)).Namespace;

            case ControlRoomOperations.PodsLogs:
                return ControlRoomJson.Read<PodsLogsRequest>(payload) is { } logs ? logs.Namespace + "/" + logs.Pod : null;

            case ControlRoomOperations.K8sEvents:
                return ControlRoomJson.Read<K8sEventsRequest>(payload)?.Namespace;

            case ControlRoomOperations.RevokeGrant:
                return ControlRoomJson.Read<ControlRoomRevokeGrantRequest>(payload)?.GrantId;

            case ControlRoomOperations.Status or ControlRoomOperations.Describe or ControlRoomOperations.GrantsList:
                return string.Empty;

            default:
                return null;
        }
    }

    /// <summary>
    /// Gets what a grant is checked against: the resource a target names, without what is asked of it. A scale is signed as <c>namespace/name@replicas</c> so that the replicas are part of what was granted, and the grant covers <c>namespace/name</c>.
    /// </summary>
    /// <param name="target">The target of the request.</param>
    /// <returns>The resource.</returns>
    public static string Resource(string target)
    {
        var at = target.IndexOf('@', StringComparison.Ordinal);
        return at < 0 ? target : target[..at];
    }
}
