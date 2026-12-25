// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Sets the replicas of one deployment.
/// </summary>
/// <param name="Namespace">The namespace of the deployment.</param>
/// <param name="Name">The name of the deployment.</param>
/// <param name="Replicas">The number of replicas wanted.</param>
public record ScaleDeploymentRequest(string Namespace, string Name, int Replicas)
{
    /// <summary>The most replicas the tunnel will set. A larger number is a mistake or an attack, not a remedy.</summary>
    public const int MaximumReplicas = 20;

    /// <summary>
    /// Gets the target the grant is signed for. The replicas are in it, so a grant for one scale cannot be used for another.
    /// </summary>
    /// <returns>The target.</returns>
    public string Target() => $"{Namespace}/{Name}@{Replicas}";
}
