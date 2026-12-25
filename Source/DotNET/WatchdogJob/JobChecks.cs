// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Operations.Checks;
using Cratis.Showrunner.Operations.Cluster;
using Cratis.Showrunner.Operations.Configuration;
using Cratis.Showrunner.Operations.Pipeline;

namespace Cratis.Showrunner.WatchdogJob;

/// <summary>
/// The checks the native job can run. They are the ones that need only the cluster's own API and plain HTTP; the checks that need a client library
/// that cannot be compiled natively stay with the watchdog that runs on the runtime.
/// </summary>
public static class JobChecks
{
    /// <summary>
    /// The names of the checks the job runs, in the order it runs them.
    /// </summary>
    public static readonly IReadOnlyList<string> Supported =
    [
        PodsCheck.CheckName,
        NodesCheck.CheckName,
        NodeResourcesCheck.CheckName,
        VolumesCheck.CheckName,
        CertificatesCheck.CheckName,
        CronJobFreshnessCheck.CheckName,
        PbmBackupsCheck.CheckName,
        RestoreDrillCheck.CheckName,
        ReadinessCheck.CheckName,
        PublicUrlsCheck.CheckName
    ];

    /// <summary>
    /// Creates the checks that are enabled and supported.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="reader">The cluster reader.</param>
    /// <param name="http">The HTTP client the checks that call an address use.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="unsupported">Receives the names that are enabled but that the job cannot run, so the caller can say so.</param>
    /// <returns>The checks.</returns>
    public static IReadOnlyList<IWatchdogCheck> Create(WatchdogSettings settings, IClusterReader reader, HttpClient http, TimeProvider timeProvider, ICollection<string> unsupported)
    {
        var checks = new List<IWatchdogCheck>();
        foreach (var name in settings.EnabledChecks)
        {
            IWatchdogCheck? check = name switch
            {
                PodsCheck.CheckName => new PodsCheck(reader),
                NodesCheck.CheckName => new NodesCheck(reader),
                NodeResourcesCheck.CheckName => new NodeResourcesCheck(reader, settings.NodeResources),
                VolumesCheck.CheckName => new VolumesCheck(reader, settings.Volumes),
                CertificatesCheck.CheckName => new CertificatesCheck(reader),
                CronJobFreshnessCheck.CheckName => new CronJobFreshnessCheck(reader, settings.CronJobs),
                PbmBackupsCheck.CheckName when settings.Pbm is { } pbm => new PbmBackupsCheck(reader, pbm.Namespace, pbm.MaximumAge),
                RestoreDrillCheck.CheckName when settings.RestoreDrill is { } drill => new RestoreDrillCheck(reader, drill.Namespace, drill.CronJob, drill.StaleAfter),
                ReadinessCheck.CheckName when settings.Readiness is { } readiness => new ReadinessCheck(reader, http, readiness, timeProvider),
                PublicUrlsCheck.CheckName => new PublicUrlsCheck(http, settings.PublicUrls, timeProvider),
                _ => null
            };

            if (check is not null)
            {
                checks.Add(check);
            }
            else if (!Supported.Contains(name))
            {
                unsupported.Add(name);
            }
        }

        return checks;
    }
}
