// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A pod, as <see cref="ControlRoomOperations.PodsList"/> reports it.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The name.</param>
/// <param name="Phase">The phase.</param>
/// <param name="Restarts">The restarts of its containers.</param>
/// <param name="Node">The node it runs on.</param>
public record ControlRoomPod(string Namespace, string Name, string Phase, int Restarts, string Node);
