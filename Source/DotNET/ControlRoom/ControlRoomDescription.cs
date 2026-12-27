// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The answer to <see cref="ControlRoomOperations.Describe"/>: what an environment offers, so that a consumer builds its tools and grant dialogs from it.
/// </summary>
/// <param name="Revision">The <see cref="ControlRoomContract"/> revision.</param>
/// <param name="Version">The version of the operator.</param>
/// <param name="Read">The offered capabilities that read.</param>
/// <param name="Write">The offered capabilities that write.</param>
/// <param name="Reach">What the environment lets a holder reach.</param>
/// <param name="MaximumActiveGrants">The most grants that may be active at once, or zero for no ceiling.</param>
/// <param name="AgentSessions">Whether agent sessions are allowed at all.</param>
public record ControlRoomDescription(
    int Revision,
    string Version,
    IReadOnlyList<ControlRoomOfferedCapability> Read,
    IReadOnlyList<ControlRoomOfferedCapability> Write,
    ControlRoomReach Reach,
    int MaximumActiveGrants,
    bool AgentSessions);
