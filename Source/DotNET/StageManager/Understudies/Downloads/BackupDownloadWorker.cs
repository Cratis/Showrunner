// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Understudies.Stagedoor;
using Microsoft.Extensions.Hosting;

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// Looks for requests for a file of a backup every few seconds, for every Understudy that is told where to read them and where to send what they ask for. A reconciliation
/// runs every few minutes, which is too slow for someone waiting for a download.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="downloads">Answers the requests read from a Chronicle inbox.</param>
/// <param name="stagedoorDownloads">Answers the requests read from Stagedoor.</param>
/// <param name="logger">The logger.</param>
public class BackupDownloadWorker(IUnderstudyCluster cluster, BackupDownloads downloads, StagedoorDownloads stagedoorDownloads, ILogger<BackupDownloadWorker> logger) : BackgroundService
{
    /// <summary>
    /// How often requests are looked for.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Makes one pass over the Understudies.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the pass is over.</returns>
    public async Task PassAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Understudy> understudies;
        try
        {
            understudies = await cluster.ListUnderstudiesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.DownloadPassFailed(exception.GetType().Name);
            return;
        }

        foreach (var understudy in understudies.Where(candidate => candidate.Spec.Reporting is { InboxSequence.Length: > 0 } or { Stagedoor: not null }))
        {
            try
            {
                await downloads.ServeAsync(understudy, cancellationToken);
                await stagedoorDownloads.ServeAsync(understudy, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One Understudy whose Chronicle cannot be reached must not keep the others from being served.
                logger.DownloadPassFailed(exception.GetType().Name);
            }
        }
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PassAsync(stoppingToken);
        }
    }
}
