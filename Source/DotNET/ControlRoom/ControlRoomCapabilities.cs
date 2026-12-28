// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The capabilities an environment can be asked to allow: named read and write abilities for every resource type Stage Manager governs. A grant names
/// capabilities from this catalogue, an environment's policy says which of them may be granted, and <c>describe</c> reports which of them the environment offers.
/// </summary>
public static class ControlRoomCapabilities
{
    /// <summary>
    /// The suffix that ends a capability that is all of a family, such as <c>chronicle.*</c>.
    /// </summary>
    public const string Wildcard = ".*";

    /// <summary>
    /// Every capability, in the order of the catalogue.
    /// </summary>
    public static readonly IReadOnlyList<ControlRoomCapability> All =
    [
        new("env.status", "Environment", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports whether the environment runs: its version and its workloads.", "status"),
        new("env.metrics", "Environment", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports the CPU and memory the pods use.", "metrics"),
        new("env.events", "Environment", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists the recent Kubernetes events of the environment."),
        new("workloads.list", "Workloads", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists deployments and stateful sets with their readiness."),
        new("k8s.restart", "Workloads", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Rolls one deployment.", "restart-deployment"),
        new("k8s.scale", "Workloads", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Sets the replicas of one deployment.", "scale-deployment"),
        new("k8s.rollback", "Workloads", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Rolls a deployment back to its previous revision."),
        new("k8s.set-image", "Workloads", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Sets the image of a container of a workload."),
        new("pods.list", "Pods", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists pods."),
        new("pods.logs", "Pods", ControlRoomAccess.Read, ControlRoomEnforcement.Stream, "Reads, or follows, the log of a pod. Redacted and bounded."),
        new("pods.delete", "Pods", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Deletes evicted pods of a namespace.", "delete-evicted-pods"),
        new("pods.exec", "Pods", ControlRoomAccess.Write, ControlRoomEnforcement.Stream, "Runs a command in a pod, as a stream."),
        new("k8s.events", "Kubernetes", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists Kubernetes events of the granted namespaces."),
        new("k8s.describe", "Kubernetes", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Describes one resource, without Secrets."),
        new("k8s.read", "Kubernetes", ControlRoomAccess.Read, ControlRoomEnforcement.ToolPod, "kubectl get, list and watch in the granted namespaces, without Secrets."),
        new("k8s.write", "Kubernetes", ControlRoomAccess.Write, ControlRoomEnforcement.ToolPod, "kubectl patch and apply on workloads and ConfigMaps in the granted namespaces."),
        new("performance.get", "Performance", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reads a Performance resource."),
        new("performance.history", "Performance", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reads the history of a Performance resource."),
        new("performance.set-image", "Performance", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Sets the image of a Performance."),
        new("performance.rollback", "Performance", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Rolls a Performance back."),
        new("performance.pause", "Performance", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Pauses a Performance."),
        new("performance.rotate-signing-keys", "Performance", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Rotates the signing keys of a Performance."),
        new("performance.set-lifetime", "Performance", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Sets the lifetime of a Performance."),
        new("production.get", "Production", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reads a Production resource."),
        new("chronicle.health", "Production", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports the health of the Chronicle runtime of a Production."),
        new("production.set-version", "Production", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Sets the version of a Production."),
        new("production.scale", "Production", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Scales a Production."),
        new("chronicle.restart", "Production", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Restarts the Chronicle runtime of a Production."),
        new("chronicle.read", "Chronicle", ControlRoomAccess.Read, ControlRoomEnforcement.ToolPod, "Reads event stores, namespaces, event types, events, observers, failed partitions, jobs, projections, read models, identities and recommendations through the Chronicle CLI."),
        new("chronicle.write", "Chronicle", ControlRoomAccess.Write, ControlRoomEnforcement.ToolPod, "Replays and retries observers, clears quarantine, resumes and stops jobs, acts on recommendations and changes subscriptions through the Chronicle CLI."),
        new("mongo.read", "MongoDB", ControlRoomAccess.Read, ControlRoomEnforcement.ToolPod, "Reads the granted databases through mongosh, as a user with role read."),
        new("mongo.stats", "MongoDB", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports sizes and counts of the granted databases."),
        new("mongo.write", "MongoDB", ControlRoomAccess.Write, ControlRoomEnforcement.ToolPod, "Writes the granted collections through mongosh, within the limits of the grant."),
        new("mongo.backup-now", "MongoDB", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Starts a backup of MongoDB through a PBM task."),
        new("backup.catalog", "Understudy", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists the backups."),
        new("backup.status", "Understudy", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports the state of the backups."),
        new("backup.run-now", "Understudy", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Runs a backup now."),
        new("backup.suspend", "Understudy", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Suspends the backups."),
        new("backup.download", "Understudy", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Downloads a backup."),
        new("restore.status", "Restore and Rehearsal", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports the state of a restore."),
        new("rehearsal.results", "Restore and Rehearsal", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reads the results of a rehearsal."),
        new("restore.run", "Restore and Rehearsal", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Runs a restore."),
        new("rehearsal.run-now", "Restore and Rehearsal", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Runs a rehearsal now."),
        new("vault.status", "Vault", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reports the state of the managed vault."),
        new("vault.unseal", "Vault", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Unseals the vault. No token leaves the environment."),
        new("vault.snapshot", "Vault", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Takes a snapshot of the vault."),
        new("certificates.list", "Certificates and Ingress", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists certificates."),
        new("ingress.list", "Certificates and Ingress", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists ingresses."),
        new("certificate.renew", "Certificates and Ingress", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Renews a certificate."),
        new("remedies.list", "Remedies", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Lists the CronJobs marked as remedies."),
        new("remedy.run", "Remedies", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Starts one run of a remedy.", "run-job"),
        new("watchdog.report", "Watchdog", ControlRoomAccess.Read, ControlRoomEnforcement.Typed, "Reads the report of the watchdog."),
        new("watchdog.run-now", "Watchdog", ControlRoomAccess.Write, ControlRoomEnforcement.Typed, "Runs the watchdog now."),
        new("grants.list", "Grants", ControlRoomAccess.Read, ControlRoomEnforcement.GrantResource, "Lists the grants of the environment.", "grants.list"),
        new("grants.revoke", "Grants", ControlRoomAccess.Write, ControlRoomEnforcement.GrantResource, "Revokes a grant.", "grants.revoke"),
    ];

    /// <summary>
    /// Maps the operations that existed before capabilities to the capability each became.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Legacy = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [ControlRoomOperations.Status] = "env.status",
        [ControlRoomOperations.Metrics] = "env.metrics",
        [ControlRoomOperations.RestartDeployment] = "k8s.restart",
        [ControlRoomOperations.ScaleDeployment] = "k8s.scale",
        [ControlRoomOperations.DeleteEvictedPods] = "pods.delete",
        [ControlRoomOperations.RunJob] = "remedy.run"
    };

    /// <summary>
    /// Finds a capability by its name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The capability, or null when it is not in the catalogue.</returns>
    public static ControlRoomCapability? Find(string name) => All.FirstOrDefault(_ => string.Equals(_.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// Finds the capability a typed operation is run under. An operation that predates capabilities answers to the capability it became.
    /// </summary>
    /// <param name="operation">The operation of a request.</param>
    /// <returns>The capability, or null when the operation is not one a capability covers.</returns>
    public static ControlRoomCapability? ForOperation(string operation) =>
        Legacy.TryGetValue(operation, out var legacy) ? Find(legacy) : Find(operation);

    /// <summary>
    /// Whether a name or a glob names a capability, or a family of the catalogue.
    /// </summary>
    /// <param name="nameOrGlob">A capability name, or a glob such as <c>chronicle.*</c>, or <c>*</c>.</param>
    /// <returns><see langword="true"/> when at least one capability in the catalogue matches it.</returns>
    public static bool IsKnown(string nameOrGlob) => All.Any(_ => Matches(nameOrGlob, _.Name));

    /// <summary>
    /// Whether a capability changes something. One that is not in the catalogue is treated as a write, because it is not known to be safe.
    /// </summary>
    /// <param name="capability">The capability name, or a glob. A glob writes when it covers any capability that writes.</param>
    /// <returns><see langword="true"/> when it writes.</returns>
    public static bool IsWrite(string capability) =>
        All.Any(_ => _.Access == ControlRoomAccess.Write && Matches(capability, _.Name)) || !IsKnown(capability);

    /// <summary>
    /// Whether a capability name falls under what a grant or a policy rule names. A glob is a name ending in <c>.*</c> that matches every capability under that prefix, or <c>*</c> alone, which matches all.
    /// </summary>
    /// <param name="pattern">The capability name, or the glob.</param>
    /// <param name="capability">The capability asked for.</param>
    /// <returns><see langword="true"/> when the pattern covers the capability.</returns>
    public static bool Matches(string pattern, string capability)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            return false;
        }

        if (pattern == "*")
        {
            return true;
        }

        return pattern.EndsWith(Wildcard, StringComparison.Ordinal)
            ? capability.StartsWith(pattern[..^1], StringComparison.Ordinal)
            : string.Equals(pattern, capability, StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether a target falls under what a grant names. A target is <c>namespace/name</c>, and a pattern may end in <c>*</c> to cover everything under a prefix. Empty covers every target.
    /// </summary>
    /// <param name="pattern">The target or target pattern of a grant, or empty.</param>
    /// <param name="target">The target of the request, or empty when it has none.</param>
    /// <returns><see langword="true"/> when the grant covers the target.</returns>
    public static bool TargetMatches(string pattern, string target)
    {
        if (string.IsNullOrEmpty(pattern) || pattern == "*")
        {
            return true;
        }

        return pattern.EndsWith('*')
            ? target.StartsWith(pattern[..^1], StringComparison.Ordinal)
            : string.Equals(pattern, target, StringComparison.Ordinal);
    }
}
