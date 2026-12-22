// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// A person asked an environment to restart a workload, and this is what came of it.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Deployment">The deployment.</param>
/// <param name="RequestedBy">An opaque id of the person.</param>
/// <param name="Succeeded">Whether the environment restarted it.</param>
/// <param name="ErrorCode">The refusal when it did not, empty otherwise.</param>
[EventType]
public record ControlRoomWorkloadRestartRequested(string Namespace, string Deployment, string RequestedBy, bool Succeeded, string ErrorCode);
