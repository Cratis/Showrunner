// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// What an environment offers, from its own <c>describe</c>, for building tools and grant dialogs. An environment on the first revision of the contract has none:
/// <see cref="Available"/> is false and every agent feature stays hidden for it.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Available">Whether the environment answered <c>describe</c>.</param>
/// <param name="ErrorCode">Why not, or empty.</param>
/// <param name="Revision">The revision of the contract the environment speaks, 1 when it does not say.</param>
/// <param name="Version">The version of its operator.</param>
/// <param name="Read">The offered capabilities that read.</param>
/// <param name="Write">The offered capabilities that write.</param>
/// <param name="Reach">What a holder can reach.</param>
/// <param name="MaximumActiveGrants">The most grants active at once, or zero.</param>
/// <param name="AgentSessions">Whether agent sessions are allowed.</param>
[ReadModel]
public record ControlRoomCapabilityCatalogue(
    string Environment,
    bool Available,
    string ErrorCode,
    int Revision,
    string Version,
    IEnumerable<ControlRoomOfferedCapability> Read,
    IEnumerable<ControlRoomOfferedCapability> Write,
    ControlRoomReach Reach,
    int MaximumActiveGrants,
    bool AgentSessions)
{
    /// <summary>
    /// Asks the environment what it offers.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="sessions">The <see cref="IControlRoomSessions"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>What it offers.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static async Task<ControlRoomCapabilityCatalogue> Offered(string environment, IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        var empty = new ControlRoomReach([], [], [], []);
        if (!ControlRoomEnvironmentIds.IsValid(environment))
        {
            return new(environment, false, ControlRoomErrors.InvalidRequest, ControlRoomContract.First, string.Empty, [], [], empty, 0, false);
        }

        var answer = await sessions.Send(environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.Describe, string.Empty, default), CancellationToken.None);
        var description = answer.Succeeded ? ControlRoomJson.Read<ControlRoomDescription>(answer.Payload.ToArray()) : null;
        return description is null
            ? new(environment, false, answer.ErrorCode, ControlRoomContract.First, sessions.Get(environment)?.Hello.Version ?? string.Empty, [], [], empty, 0, false)
            : new(environment, true, string.Empty, description.Revision, description.Version, description.Read, description.Write, description.Reach, description.MaximumActiveGrants, description.AgentSessions);
    }
}
