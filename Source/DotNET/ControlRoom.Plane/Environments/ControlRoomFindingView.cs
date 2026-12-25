// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// A finding that is open in an environment right now, read from the environment itself rather than from the facts it published, so it is right even when a fact was missed.
/// </summary>
/// <param name="Key">The stable key of the finding.</param>
/// <param name="Severity">How bad it is.</param>
/// <param name="FirstSeen">When it was first seen.</param>
[ReadModel]
public record ControlRoomFindingView(string Key, string Severity, DateTimeOffset FirstSeen)
{
    /// <summary>
    /// Asks the environment which findings are open.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="sessions">The sessions.</param>
    /// <param name="operators">The operator.</param>
    /// <returns>The open findings.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static async Task<IEnumerable<ControlRoomFindingView>> Of(string environment, IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        if (!ControlRoomEnvironmentIds.IsValid(environment))
        {
            return [];
        }

        var answer = await sessions.Send(environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.Findings, string.Empty, default), CancellationToken.None);
        var findings = answer.Succeeded ? ControlRoomJson.Read<ControlRoomFindingsAnswer>(answer.Payload.ToArray()) : null;
        return findings is null ? [] : [.. findings.Findings.Select(_ => new ControlRoomFindingView(_.Key, _.Severity, _.FirstSeen))];
    }
}
