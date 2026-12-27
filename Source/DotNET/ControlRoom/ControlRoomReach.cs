// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What an environment lets a holder reach.
/// </summary>
/// <param name="Namespaces">The Kubernetes namespaces.</param>
/// <param name="Productions">The Productions, as <c>namespace/name</c>.</param>
/// <param name="EventStores">The Chronicle event stores.</param>
/// <param name="Databases">The MongoDB databases.</param>
public record ControlRoomReach(IReadOnlyList<string> Namespaces, IReadOnlyList<string> Productions, IReadOnlyList<string> EventStores, IReadOnlyList<string> Databases);
