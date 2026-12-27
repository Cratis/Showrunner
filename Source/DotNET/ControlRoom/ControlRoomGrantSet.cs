// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Every grant an environment holds, which it sends after a reconnect, so that the control plane never holds a grant the environment has dropped.
/// </summary>
/// <param name="Grants">The grants.</param>
public record ControlRoomGrantSet(IReadOnlyList<ControlRoomGrantState> Grants);
