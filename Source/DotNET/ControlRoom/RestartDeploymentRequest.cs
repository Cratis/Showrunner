// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The request of <see cref="ControlRoomOperations.RestartDeployment"/>.
/// </summary>
/// <param name="Namespace">The namespace of the deployment.</param>
/// <param name="Name">The name of the deployment.</param>
public record RestartDeploymentRequest(string Namespace, string Name);
