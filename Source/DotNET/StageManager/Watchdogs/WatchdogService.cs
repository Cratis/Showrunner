// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Performances;
using Microsoft.Extensions.Hosting;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Keeps the watchdog the operator is configured to have. When it is on, the CronJob that runs the job exists as the settings describe it, and what
/// the job reports is published as facts. When it is off, the CronJob is not there. The operator is the only thing that creates it.
/// </summary>
/// <param name="settings">The settings of the watchdog.</param>
/// <param name="resources">The cluster resources.</param>
/// <param name="publisher">Publishes what changed.</param>
/// <param name="systems">Publishes which systems the environment runs.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
public class WatchdogService(WatchdogSettings settings, IClusterResources resources, WatchdogPublisher publisher, SystemsPublisher systems, TimeProvider timeProvider, ILogger<WatchdogService> logger) : BackgroundService
{
    /// <summary>
    /// How often the operator looks at the report. The job runs at its own interval; reading a ConfigMap is cheap, and looking often is what makes a failed or
    /// silent watchdog noticed soon.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How long the CronJob is left alone before it is applied again, which puts it back when someone deleted it.
    /// </summary>
    public static readonly TimeSpan ReapplyAfter = TimeSpan.FromMinutes(10);

    DateTimeOffset _applied = DateTimeOffset.MinValue;
    bool _removed;

    /// <summary>
    /// Does one pass.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the pass is done.</returns>
    public async Task PassAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!settings.Enabled)
            {
                if (!_removed)
                {
                    await resources.DeleteAsync<V1CronJob>(settings.Namespace, settings.ResourceName, cancellationToken);
                    _removed = true;
                }

                return;
            }

            if (settings.Problems.Count > 0)
            {
                foreach (var problem in settings.Problems)
                {
                    logger.ConfigurationProblem(problem);
                }

                return;
            }

            _removed = false;
            if (timeProvider.GetUtcNow() - _applied >= ReapplyAfter)
            {
                await resources.ApplyAsync(WatchdogWorkload.CronJob(settings), cancellationToken);
                _applied = timeProvider.GetUtcNow();
                logger.Scheduled(settings.ResourceName, WatchdogSchedule.CronOf(settings.Interval));
            }

            if (await publisher.PublishAsync(settings, cancellationToken) is var count and > 0)
            {
                logger.Published(count);
            }

            if (await systems.PublishAsync(settings, cancellationToken) is var found and > 0)
            {
                logger.PublishedSystems(found);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The kind of failure only: what the API or Chronicle said can echo an address or a credential.
            logger.PassFailed(exception.GetType().Name);
        }
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await PassAsync(stoppingToken);
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PassAsync(stoppingToken);
        }
    }
}
