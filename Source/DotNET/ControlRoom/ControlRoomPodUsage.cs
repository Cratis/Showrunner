// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What one pod uses.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The name of the pod.</param>
/// <param name="CpuMillis">The CPU in use, in millicores.</param>
/// <param name="MemoryBytes">The memory in use.</param>
public record ControlRoomPodUsage(string Namespace, string Name, long CpuMillis, long MemoryBytes);
