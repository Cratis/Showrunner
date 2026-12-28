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
    /// Takes one key out of a Secret and notes others in it, leaving everything else the Secret holds as it is. A Secret that is not there is left alone.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="name">The name of the Secret.</param>
    /// <param name="key">The key to take out.</param>
    /// <param name="notes">What to write beside it.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task RemoveSecretKey(string @namespace, string name, string key, IReadOnlyDictionary<string, string> notes, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the contents of a Secret, creating it when it is not there. A Secret that exists and belongs to something other than the owner is not
    /// touched, and the call fails: the name of a Secret in a resource is not a way to overwrite what is already in the namespace.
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
    /// Sets the replicas of a deployment.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="name">The name.</param>
    /// <param name="replicas">The replicas.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the deployment exists.</returns>
    Task<bool> ScaleDeployment(string @namespace, string name, int replicas, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the evicted pods of a namespace.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How many pods were deleted.</returns>
    Task<int> DeleteEvictedPods(string @namespace, CancellationToken cancellationToken);

    /// <summary>
    /// Starts one run of a CronJob that is marked as a remedy.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="cronJob">The CronJob.</param>
    /// <param name="runId">A stable id of the request, which names the Job so a repeat does not start a second.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The name of the Job, or <see langword="null"/> when the CronJob does not exist or is not marked as a remedy.</returns>
    Task<string?> RunJob(string @namespace, string cronJob, string runId, CancellationToken cancellationToken);

    /// <summary>
    /// Reads what the pods of the namespaces use.
    /// </summary>
    /// <param name="namespaces">The namespaces.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The usage, or <see langword="null"/> when the cluster has no metrics API.</returns>
    Task<IReadOnlyList<ControlRoomPodUsage>?> ListPodUsage(IEnumerable<string> namespaces, CancellationToken cancellationToken);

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

    /// <summary>
    /// Lists the grants an environment holds in a namespace.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The grants.</returns>
    Task<IReadOnlyList<ControlRoomGrantResource>> ListGrants(string @namespace, CancellationToken cancellationToken);

    /// <summary>
    /// Gets one grant.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="name">The name, which is the id of the grant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The grant, or <see langword="null"/> when the environment holds none by that name.</returns>
    Task<ControlRoomGrantResource?> GetGrant(string @namespace, string name, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a grant, or replaces the spec of one that exists and keeps its status. The environment accepts a grant only once this has returned.
    /// </summary>
    /// <param name="grant">The grant.</param>
    /// <param name="owner">The control room that owns it.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The grant as it is stored.</returns>
    Task<ControlRoomGrantResource> SaveGrant(ControlRoomGrantResource grant, ControlRoom owner, CancellationToken cancellationToken);

    /// <summary>
    /// Writes the status of a grant.
    /// </summary>
    /// <param name="grant">The grant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task UpdateGrantStatus(ControlRoomGrantResource grant, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a grant. What was minted for it is owned by it and goes with it.
    /// </summary>
    /// <param name="grant">The grant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task DeleteGrant(ControlRoomGrantResource grant, CancellationToken cancellationToken);

    /// <summary>
    /// Records an event on a grant, which is how the environment keeps its audit.
    /// </summary>
    /// <param name="grant">The grant.</param>
    /// <param name="type">Normal or Warning.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task RecordGrantEvent(ControlRoomGrantResource grant, string type, string reason, string message, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the Productions of the namespaces.
    /// </summary>
    /// <param name="namespaces">The namespaces.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The Productions, as <c>namespace/name</c>.</returns>
    Task<IReadOnlyList<string>> ListProductions(IEnumerable<string> namespaces, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the pods of the namespaces.
    /// </summary>
    /// <param name="namespaces">The namespaces.</param>
    /// <param name="limit">The most pods to return.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The pods, and whether there were more.</returns>
    Task<(IReadOnlyList<ControlRoomPod> Pods, bool More)> ListPods(IEnumerable<string> namespaces, int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the end of the log of a pod.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="pod">The pod.</param>
    /// <param name="container">The container, or empty.</param>
    /// <param name="tailLines">How many of the last lines.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The log, or <see langword="null"/> when there is no such pod.</returns>
    Task<string?> ReadPodLog(string @namespace, string pod, string container, int tailLines, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the Kubernetes events of a namespace, the most recent first.
    /// </summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="limit">The most events to return.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The events, and whether there were more.</returns>
    Task<(IReadOnlyList<ControlRoomKubernetesEvent> Events, bool More)> ListEvents(string @namespace, int limit, CancellationToken cancellationToken);
}
