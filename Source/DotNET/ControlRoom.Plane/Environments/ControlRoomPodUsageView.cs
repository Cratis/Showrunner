// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// What the pods of an environment use right now. It is pulled from the environment when someone asks, over the tunnel, and kept nowhere.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The pod.</param>
/// <param name="CpuMillis">The CPU in use, in millicores.</param>
/// <param name="MemoryBytes">The memory in use.</param>
[ReadModel]
public record ControlRoomPodUsageView(string Namespace, string Name, long CpuMillis, long MemoryBytes)
{
    /// <summary>
    /// Asks the environment what its pods use.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="sessions">The sessions.</param>
    /// <param name="operators">The operator.</param>
    /// <returns>The heaviest pods, bounded by the environment.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static async Task<IEnumerable<ControlRoomPodUsageView>> Usage(string environment, IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        if (!ControlRoomEnvironmentIds.IsValid(environment))
        {
            return [];
        }

        var answer = await sessions.Send(environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.Metrics, string.Empty, ControlRoomJson.Write(new MetricsRequest(string.Empty))), CancellationToken.None);
        var metrics = answer.Succeeded ? ControlRoomJson.Read<ControlRoomMetricsAnswer>(answer.Payload.ToArray()) : null;
        return metrics is null ? [] : [.. metrics.Pods.Select(_ => new ControlRoomPodUsageView(_.Namespace, _.Name, _.CpuMillis, _.MemoryBytes))];
    }
}
