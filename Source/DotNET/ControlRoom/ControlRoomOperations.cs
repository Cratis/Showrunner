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

    /// <summary>Reports what the environment offers: the capabilities its policy allows and its operator implements, with their schemas, and what a holder can reach. Answered to any valid proof.</summary>
    public const string Describe = "describe";

    /// <summary>Stores a grant that the control plane signed, as a <c>ControlRoomGrant</c> resource, after checking it against the environment's policy.</summary>
    public const string PutGrant = "grant.put";

    /// <summary>Lists the grants the environment holds.</summary>
    public const string GrantsList = "grants.list";

    /// <summary>Revokes a grant, or only its write capabilities.</summary>
    public const string RevokeGrant = "grants.revoke";

    /// <summary>Lists pods, a page at a time.</summary>
    public const string PodsList = "pods.list";

    /// <summary>Reads the end of the log of a pod, redacted and bounded.</summary>
    public const string PodsLogs = "pods.logs";

    /// <summary>Lists Kubernetes events, a page at a time.</summary>
    public const string K8sEvents = "k8s.events";

    /// <summary>The operations that were part of the first revision of the contract.</summary>
    public static readonly IReadOnlyList<string> Original = [Status, RestartDeployment, ScaleDeployment, DeleteEvictedPods, RunJob, Metrics];

    /// <summary>Every operation the tunnel knows.</summary>
    public static readonly IReadOnlyList<string> All = [Status, RestartDeployment, ScaleDeployment, DeleteEvictedPods, RunJob, Metrics, Describe, PutGrant, GrantsList, RevokeGrant, PodsList, PodsLogs, K8sEvents];
}
