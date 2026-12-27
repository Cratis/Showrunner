// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// A request ran under a grant, or was refused. The control plane's side of the audit; the environment keeps its own. The event source is the id of the grant.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Person">An opaque id of the person the work was for.</param>
/// <param name="Actor">The agent acting, or empty.</param>
/// <param name="Session">The session.</param>
/// <param name="Operation">The operation.</param>
/// <param name="Target">What it acted on.</param>
/// <param name="Succeeded">Whether it ran.</param>
/// <param name="ErrorCode">The refusal, or empty.</param>
/// <param name="Bytes">The size of the answer.</param>
[EventType]
public record ControlRoomAccessAudited(string Environment, string Person, string Actor, string Session, string Operation, string Target, bool Succeeded, string ErrorCode, int Bytes);
