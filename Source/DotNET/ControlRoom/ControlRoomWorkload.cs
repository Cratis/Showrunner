// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The state of one deployment or stateful set.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The name.</param>
/// <param name="Kind">Deployment or StatefulSet.</param>
/// <param name="Desired">How many replicas are wanted.</param>
/// <param name="Ready">How many are ready.</param>
public record ControlRoomWorkload(string Namespace, string Name, string Kind, int Desired, int Ready)
{
    /// <summary>
    /// Gets a value indicating whether every wanted replica is ready.
    /// </summary>
    public bool Healthy => Ready >= Desired;
}
