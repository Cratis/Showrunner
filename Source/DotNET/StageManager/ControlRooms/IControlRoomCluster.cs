// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// What a control room does in the cluster, and nothing else.
/// </summary>
public interface IControlRoomCluster
{
    /// <summary>
    /// Gets the value of a key of a Secret.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="name">The name of the Secret.</param>
    /// <param name="key">The key.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The value, or null when there is none.</returns>
    Task<string?> GetSecretValue(string @namespace, string name, string key, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the contents of a Secret, creating it when it is not there.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="name">The name of the Secret.</param>
    /// <param name="values">What the Secret holds.</param>
    /// <param name="owner">The control room that owns the Secret, so it goes with it, or null.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task WriteSecret(string @namespace, string name, IReadOnlyDictionary<string, string> values, ControlRoom? owner, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the state of the deployments and stateful sets in the namespaces.
    /// </summary>
    /// <param name="namespaces">The namespaces.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The workloads.</returns>
    Task<IReadOnlyList<ControlRoomWorkload>> ListWorkloads(IEnumerable<string> namespaces, CancellationToken cancellationToken);

    /// <summary>
    /// Restarts a deployment with a rolling restart.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="name">The name of the deployment.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>True when the deployment was found and restarted.</returns>
    Task<bool> RestartDeployment(string @namespace, string name, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the control rooms in the cluster.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The control rooms.</returns>
    Task<IReadOnlyList<ControlRoom>> ListControlRooms(CancellationToken cancellationToken);

    /// <summary>
    /// Writes the status of a control room.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task UpdateStatus(ControlRoom controlRoom, CancellationToken cancellationToken);
}
