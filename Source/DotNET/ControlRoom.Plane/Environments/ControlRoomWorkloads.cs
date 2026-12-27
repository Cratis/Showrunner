// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// One deployment or stateful set of an environment, as the environment itself reports it.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The name.</param>
/// <param name="Kind">Deployment or StatefulSet.</param>
/// <param name="Desired">How many replicas it should have.</param>
/// <param name="Ready">How many are ready.</param>
/// <param name="Healthy">Whether all that should be are ready.</param>
[ReadModel]
public record ControlRoomWorkloadView(string Namespace, string Name, string Kind, int Desired, int Ready, bool Healthy)
{
    /// <summary>
    /// Asks an environment, through its tunnel, which workloads it runs and whether they are ready.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="sessions">The tunnels that are open.</param>
    /// <param name="operators">The person asking.</param>
    /// <returns>The workloads; none when the environment is not connected or did not answer.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static async Task<IEnumerable<ControlRoomWorkloadView>> Running(string environment, IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        if (!ControlRoomEnvironmentIds.IsValid(environment))
        {
            return [];
        }

        var answer = await sessions.Send(environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.Status, string.Empty, default), CancellationToken.None);
        var status = answer.Succeeded ? ControlRoomJson.Read<ControlRoomStatusAnswer>(answer.Payload.ToArray()) : null;
        return status is null ? [] : [.. status.Workloads.Select(_ => new ControlRoomWorkloadView(_.Namespace, _.Name, _.Kind, _.Desired, _.Ready, _.Healthy))];
    }
}
