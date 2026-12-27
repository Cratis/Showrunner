// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The payload of <see cref="ControlRoomOperations.K8sEvents"/>.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="PageSize">The size of a page.</param>
public record K8sEventsRequest(string Namespace, int PageSize = 0);
