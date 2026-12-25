// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The operations an environment may be asked to run. The tunnel carries these and nothing else: it is typed operations, not a proxy of
/// arbitrary calls. An environment answers only the ones its control room resource allows.
/// </summary>
public static class ControlRoomOperations
{
    /// <summary>Reports whether the environment is running: its version and the state of its workloads.</summary>
    public const string Status = "status";

    /// <summary>Restarts one deployment with a rolling restart.</summary>
    public const string RestartDeployment = "restart-deployment";

    /// <summary>Sets the replicas of one deployment, from 0 to <see cref="ScaleDeploymentRequest.MaximumReplicas"/>.</summary>
    public const string ScaleDeployment = "scale-deployment";

    /// <summary>Deletes the pods of a namespace that the kubelet evicted. A pod that is Failed for another reason is left alone.</summary>
    public const string DeleteEvictedPods = "delete-evicted-pods";

    /// <summary>
    /// Starts one run of a CronJob that its owner has marked as a remedy (the label <see cref="RunJobRequest.RemedyLabel"/>). The product ships the fix as a CronJob it keeps suspended; the
    /// environment only starts it, and does not know what it does.
    /// </summary>
    public const string RunJob = "run-job";

    /// <summary>Reports the CPU and memory the pods of the allowed namespaces use, from the cluster's metrics API.</summary>
    public const string Metrics = "metrics";

    /// <summary>Reports the findings of the environment's watchdog that are open, so the control plane can correct what it believes after a missed fact.</summary>
    public const string Findings = "findings";

    /// <summary>Every operation the tunnel knows.</summary>
    public static readonly IReadOnlyList<string> All = [Status, RestartDeployment, ScaleDeployment, DeleteEvictedPods, RunJob, Metrics, Findings];
}
