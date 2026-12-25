// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// Someone, a person or a policy of the control plane, asked an environment to run a remedy, and this is what came of it. The restart of a workload has an event of its own;
/// every other remedy is this one, so the history of what was done to an environment, and why it was done again, is one stream.
/// </summary>
/// <param name="Operation">The operation, one of <see cref="ControlRoomOperations"/>.</param>
/// <param name="Target">What it was run on, such as <c>namespace/name</c>.</param>
/// <param name="RequestedBy">An opaque id of whoever asked.</param>
/// <param name="Succeeded">Whether the environment ran it.</param>
/// <param name="ErrorCode">The stable code of the refusal or failure, or empty.</param>
[EventType]
public record ControlRoomRemedyRequested(string Operation, string Target, string RequestedBy, bool Succeeded, string ErrorCode);
