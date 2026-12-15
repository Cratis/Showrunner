// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Builds the CronJob that runs the watchdog job. Nothing secret is in it: the job reads the cluster with its service account and leaves its report
/// in a ConfigMap, and the operator is the only one that talks to Chronicle.
/// </summary>
public static class WatchdogWorkload
{
    /// <summary>
    /// The label every object of the watchdog carries.
    /// </summary>
    public const string Label = "showrunner.cratis.io/watchdog";

    /// <summary>
    /// Builds the CronJob.
    /// </summary>
    /// <param name="settings">The settings of the watchdog.</param>
    /// <returns>The CronJob.</returns>
    public static V1CronJob CronJob(WatchdogSettings settings)
    {
        var labels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["app.kubernetes.io/name"] = "watchdog",
            ["app.kubernetes.io/instance"] = settings.ResourceName,
            ["app.kubernetes.io/part-of"] = "showrunner",
            ["app.kubernetes.io/managed-by"] = "stage-manager",
            [Label] = settings.ResourceName
        };

        return new V1CronJob
        {
            ApiVersion = "batch/v1",
            Kind = "CronJob",
            Metadata = new V1ObjectMeta { Name = settings.ResourceName, NamespaceProperty = settings.Namespace, Labels = labels },
            Spec = new V1CronJobSpec
            {
                Schedule = WatchdogSchedule.CronOf(settings.Interval),
                ConcurrencyPolicy = "Forbid",
                StartingDeadlineSeconds = 120,
                SuccessfulJobsHistoryLimit = 1,
                FailedJobsHistoryLimit = 3,
                JobTemplate = new V1JobTemplateSpec
                {
                    Metadata = new V1ObjectMeta { Labels = labels },
                    Spec = new V1JobSpec
                    {
                        BackoffLimit = 0,
                        ActiveDeadlineSeconds = 240,
                        TtlSecondsAfterFinished = 3600,
                        Template = new V1PodTemplateSpec
                        {
                            Metadata = new V1ObjectMeta { Labels = labels },
                            Spec = new V1PodSpec
                            {
                                RestartPolicy = "Never",
                                ServiceAccountName = settings.ServiceAccount,
                                SecurityContext = new V1PodSecurityContext { RunAsNonRoot = true, SeccompProfile = new V1SeccompProfile { Type = "RuntimeDefault" } },
                                Containers =
                                [
                                    new V1Container
                                    {
                                        Name = "watchdog",
                                        Image = settings.Image,
                                        Env = Environment(settings),
                                        Resources = new V1ResourceRequirements
                                        {
                                            Requests = new Dictionary<string, ResourceQuantity> { ["cpu"] = new("10m"), ["memory"] = new("16Mi") },
                                            Limits = new Dictionary<string, ResourceQuantity> { ["memory"] = new("64Mi") }
                                        },
                                        SecurityContext = new V1SecurityContext
                                        {
                                            AllowPrivilegeEscalation = false,
                                            ReadOnlyRootFilesystem = true,
                                            Capabilities = new V1Capabilities { Drop = ["ALL"] }
                                        }
                                    }
                                ]
                            }
                        }
                    }
                }
            }
        };
    }

    static List<V1EnvVar> Environment(WatchdogSettings settings)
    {
        var environment = new List<V1EnvVar>
        {
            new() { Name = "POD_NAMESPACE", ValueFrom = new V1EnvVarSource { FieldRef = new V1ObjectFieldSelector { FieldPath = "metadata.namespace" } } },
            new() { Name = "WATCHDOG_NAMESPACE", Value = settings.Namespace },
            new() { Name = "WATCHDOG_DEPLOYMENT", Value = settings.Name },
            new() { Name = "WATCHDOG_CHECKS", Value = string.Join(',', settings.Checks) },
            new() { Name = "WATCHDOG_STATE_CONFIGMAP", Value = settings.StateConfigMap },
            new() { Name = "WATCHDOG_CRONJOB", Value = settings.ResourceName },
            new() { Name = "WATCHDOG_SCHEDULE", Value = WatchdogSchedule.CronOf(settings.Interval) }
        };

        if (settings.PublicUrls.Count > 0)
        {
            environment.Add(new V1EnvVar { Name = "PUBLIC_URLS", Value = string.Join(',', settings.PublicUrls) });
        }

        return environment;
    }
}
