// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Creates the Deployment and the Service of a workload. Every Service is ClusterIP: nothing but the Ingress to AuthProxy is reachable from outside.
/// </summary>
public static class WorkloadFactory
{
    /// <summary>
    /// Creates the Deployment of a workload.
    /// </summary>
    /// <param name="performance">The Performance that owns it.</param>
    /// <param name="workload">The workload.</param>
    /// <returns>The Deployment.</returns>
    public static V1Deployment Deployment(Performance performance, WorkloadDefinition workload)
    {
        var labels = PerformanceMetadata.Labels(performance, workload.Component);
        var volumes = new List<V1Volume>();
        var mounts = new List<V1VolumeMount>();

        foreach (var mount in workload.SecretMounts)
        {
            volumes.Add(new() { Name = mount.VolumeName, Projected = new() { DefaultMode = 0x120, Sources = [.. mount.Sources.Select(ProjectedSource)] } });
            mounts.Add(new() { Name = mount.VolumeName, MountPath = mount.MountPath, ReadOnlyProperty = true });
        }

        foreach (var mount in workload.ConfigMapMounts)
        {
            volumes.Add(new() { Name = mount.VolumeName, ConfigMap = new() { Name = mount.ConfigMapName } });
            if (mount.Files is null)
            {
                mounts.Add(new() { Name = mount.VolumeName, MountPath = mount.MountPath, ReadOnlyProperty = true });
                continue;
            }

            // A folder mount exposes each key as a symbolic link, which a static file server reports with the length
            // of the link. One mount per file, by sub path, serves the real file.
            mounts.AddRange(mount.Files.Select(file => new V1VolumeMount
            {
                Name = mount.VolumeName,
                MountPath = $"{mount.MountPath}/{file}",
                SubPath = file,
                ReadOnlyProperty = true
            }));
        }

        var shape = workload.Shape ?? new PodShape();
        volumes.AddRange(shape.Volumes ?? []);
        mounts.AddRange(shape.VolumeMounts ?? []);

        return new()
        {
            ApiVersion = "apps/v1",
            Kind = "Deployment",
            Metadata = WithRetention(PerformanceMetadata.Create(performance, workload.Name, workload.Component), performance),
            Spec = new()
            {
                Replicas = workload.Replicas,
                Strategy = Strategy(workload),
                Selector = new() { MatchLabels = labels },
                Template = new()
                {
                    Metadata = new()
                    {
                        Labels = labels,
                        Annotations = new Dictionary<string, string> { [PerformanceMetadata.ConfigRevisionAnnotation] = workload.ConfigRevision }
                    },
                    Spec = new()
                    {
                        AutomountServiceAccountToken = shape.KubernetesAccess,
                        SecurityContext = new() { RunAsNonRoot = true, RunAsUser = 10001, RunAsGroup = 10001, FsGroup = 10001, SeccompProfile = new() { Type = "RuntimeDefault" } },
                        Volumes = volumes,
                        TopologySpreadConstraints = SpreadAcrossNodes(workload, labels),
                        NodeSelector = shape.NodeSelector?.Count > 0 ? shape.NodeSelector.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal) : null,
                        ImagePullSecrets = shape.ImagePullSecrets?.Count > 0 ? [.. shape.ImagePullSecrets.Select(name => new V1LocalObjectReference { Name = name })] : null,
                        InitContainers = shape.InitContainers?.Count > 0 ? [.. shape.InitContainers] : null,
                        Containers =
                        [
                            new()
                            {
                                Name = workload.Component,
                                Image = workload.Image,
                                Ports = [new() { Name = "http", ContainerPort = workload.Port }, .. HttpsContainerPort(workload)],
                                Env = Environment(workload),
                                VolumeMounts = mounts,
                                Resources = workload.Resources,
                                ReadinessProbe = workload.ReadinessPath is { } path
                                    ? new() { HttpGet = new() { Path = path, Port = "http" }, PeriodSeconds = 5 }
                                    : new() { TcpSocket = new() { Port = "http" }, PeriodSeconds = 5 },
                                StartupProbe = shape.StartupPath is { } startup ? new() { HttpGet = new() { Path = startup, Port = "http" }, PeriodSeconds = 5, FailureThreshold = 60 } : null,
                                LivenessProbe = shape.LivenessPath is { } liveness ? new() { HttpGet = new() { Path = liveness, Port = "http" }, PeriodSeconds = 10 } : null,
                                SecurityContext = new() { AllowPrivilegeEscalation = false, Capabilities = new() { Drop = ["ALL"] } }
                            }
                        ]
                    }
                }
            }
        };
    }

    /// <summary>
    /// Creates the ClusterIP Service of a workload.
    /// </summary>
    /// <param name="performance">The Performance that owns it.</param>
    /// <param name="workload">The workload.</param>
    /// <returns>The Service.</returns>
    public static V1Service Service(Performance performance, WorkloadDefinition workload) => new()
    {
        ApiVersion = "v1",
        Kind = "Service",
        Metadata = PerformanceMetadata.Create(performance, workload.Name, workload.Component),
        Spec = new()
        {
            Type = "ClusterIP",
            Selector = PerformanceMetadata.Labels(performance, workload.Component),
            Ports = [new() { Name = "http", Port = workload.Port, TargetPort = "http" }, .. HttpsServicePort(workload)]
        }
    };

    /// <summary>
    /// Creates the headless Service whose DNS name resolves to each ready pod of a workload, which AuthProxy's sticky routing pins a browser to.
    /// </summary>
    /// <param name="performance">The Performance that owns it.</param>
    /// <param name="workload">The workload.</param>
    /// <param name="name">The name of the Service.</param>
    /// <returns>The Service.</returns>
    public static V1Service ReplicaService(Performance performance, WorkloadDefinition workload, string name) => new()
    {
        ApiVersion = "v1",
        Kind = "Service",
        Metadata = PerformanceMetadata.Create(performance, name, workload.Component),
        Spec = new()
        {
            // Headless and ready pods only: a pod that is starting or going is not named, so no browser is pinned to it.
            Type = "ClusterIP",
            ClusterIP = "None",
            PublishNotReadyAddresses = false,
            Selector = PerformanceMetadata.Labels(performance, workload.Component),
            Ports = [new() { Name = "http", Port = workload.Port, TargetPort = "http" }, .. HttpsServicePort(workload)]
        }
    };

    /// <summary>
    /// Tells the image retention how many versions of the images of the Deployment to keep, when the Performance says.
    /// </summary>
    /// <param name="metadata">The metadata of the Deployment.</param>
    /// <param name="performance">The Performance.</param>
    /// <returns>The metadata.</returns>
    static V1ObjectMeta WithRetention(V1ObjectMeta metadata, Performance performance)
    {
        if (performance.Spec.ImageRetention is >= 1 and var keep)
        {
            metadata.Annotations = new Dictionary<string, string>(StringComparer.Ordinal) { [PerformanceMetadata.ImageRetentionAnnotation] = keep.ToString(System.Globalization.CultureInfo.InvariantCulture) };
        }

        return metadata;
    }

    static V1ContainerPort[] HttpsContainerPort(WorkloadDefinition workload) =>
        workload.HttpsPort is { } port ? [new() { Name = "https", ContainerPort = port }] : [];

    static V1ServicePort[] HttpsServicePort(WorkloadDefinition workload) =>
        workload.HttpsPort is { } port ? [new() { Name = "https", Port = port, TargetPort = "https" }] : [];

    /// <summary>
    /// Spreads the replicas over the nodes. Replicas that share a node are one failure, not several. The constraint is hard, so a replica waits
    /// for a node of its own rather than doubling up; a maxSkew of 1 leaves room for the surge pod of a rolling update. Nodes the pod cannot tolerate are not counted as domains: a tainted node with no replica on it would otherwise hold the minimum at zero and keep the surge pod out. Each revision is spread on its own (the pod template hash): counted together, the pods of the old revision
    /// that a rollout is about to remove would let two new pods settle on one node.
    /// </summary>
    /// <param name="workload">The workload.</param>
    /// <param name="labels">The labels that select the pods of the workload.</param>
    /// <returns>The constraints, or null for a single replica.</returns>
    static List<V1TopologySpreadConstraint>? SpreadAcrossNodes(WorkloadDefinition workload, IDictionary<string, string> labels) =>
        workload.Replicas > 1
            ? [new() { MaxSkew = 1, TopologyKey = "kubernetes.io/hostname", WhenUnsatisfiable = "DoNotSchedule", NodeTaintsPolicy = "Honor", MatchLabelKeys = ["pod-template-hash"], LabelSelector = new() { MatchLabels = labels } }]
            : null;

    static List<V1EnvVar> Environment(WorkloadDefinition workload) =>
    [

        // The address of the pod itself, so that replicas of an application that clusters its own silos can reach one another.
        .. workload.Replicas > 1 ? [new V1EnvVar { Name = "POD_IP", ValueFrom = new() { FieldRef = new() { FieldPath = "status.podIP" } } }] : Array.Empty<V1EnvVar>(),
        .. workload.Environment.Select(pair => new V1EnvVar { Name = pair.Key, Value = pair.Value })
            .Concat((workload.SecretEnvironment ?? new Dictionary<string, ResolvedSecretRef>()).Select(pair => new V1EnvVar
            {
                Name = pair.Key,
                ValueFrom = new() { SecretKeyRef = new() { Name = pair.Value.SecretName, Key = pair.Value.Key } }
            }))
            .OrderBy(variable => variable.Name, StringComparer.Ordinal)
    ];

    static V1VolumeProjection ProjectedSource(SecretSource source) => new()
    {
        Secret = new()
        {
            Name = source.SecretName,
            Items = source.Items?.Select(item => new V1KeyToPath { Key = item.Key, Path = item.Value }).ToList()
        }
    };

    static V1DeploymentStrategy? Strategy(WorkloadDefinition workload) => workload switch
    {
        { StopBeforeRollout: true } => new() { Type = "Recreate" },
        { KeepServingDuringRollout: true } => new() { Type = "RollingUpdate", RollingUpdate = new() { MaxSurge = 1, MaxUnavailable = 0 } },
        _ => null
    };
}
