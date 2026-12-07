// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Reports what happened to backups: publishes the public facts to every sink and counts them. A fact is published once the operator has seen the job finish,
/// and it is published under an id taken from the job or the backup, so the operator restarting and seeing the same job again repeats nothing a consumer would count twice.
/// </summary>
/// <param name="sinks">Where facts are published.</param>
/// <param name="metrics">The metrics.</param>
[Singleton]
public class UnderstudyReporter(IEnumerable<IUnderstudyEventSink> sinks, UnderstudyMetrics metrics)
{
    /// <summary>
    /// Gets the id a backup run has in the contracts: its place in the catalog without the manifest file.
    /// </summary>
    /// <param name="entry">The run.</param>
    /// <returns>The id.</returns>
    public static string BackupIdOf(CatalogEntry entry) => entry.RunPrefix.TrimEnd('/');

    /// <summary>
    /// Reports that a backup run was taken.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="entry">The run.</param>
    /// <param name="kind">The kind of job that took it.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published.</returns>
    public async Task BackupTakenAsync(Understudy understudy, CatalogEntry entry, string kind, CancellationToken cancellationToken)
    {
        await PublishBackupAsync(understudy, entry, cancellationToken);
        metrics.CountRun(entry.Manifest.Production, kind, "taken");
    }

    /// <summary>
    /// Reports a backup that was taken before the destination was connected. It is the same fact, so the destination records it once; it is not a run, so it is not counted as one.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="entry">The backup.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the facts were published.</returns>
    public Task BackupKnownAsync(Understudy understudy, CatalogEntry entry, CancellationToken cancellationToken) => PublishBackupAsync(understudy, entry, cancellationToken);

    /// <summary>
    /// Reports that a backup job failed.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="jobName">The job that failed.</param>
    /// <param name="kind">The kind of job.</param>
    /// <param name="failedAt">When it failed.</param>
    /// <param name="reason">Why it failed.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published.</returns>
    public async Task BackupFailedAsync(Understudy understudy, string production, string jobName, string kind, DateTimeOffset failedAt, string reason, CancellationToken cancellationToken)
    {
        var payload = new BackupFailed(production, jobName, failedAt, kind, reason);
        await PublishAsync(understudy, new($"BackupFailed:{jobName}", nameof(BackupFailed), payload, true), cancellationToken);
        metrics.CountRun(production, kind, "failed");
    }

    /// <summary>
    /// Reports that a file of a backup was sent to the operator on request.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="backup">The backup the file is of.</param>
    /// <param name="file">The file.</param>
    /// <param name="transferId">The transfer it was sent under, which makes the fact the same fact when it is published twice.</param>
    /// <param name="downloadedAt">When it was sent.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published.</returns>
    public async Task BackupDownloadedAsync(Understudy understudy, string production, string backup, string file, string transferId, DateTimeOffset downloadedAt, CancellationToken cancellationToken)
    {
        var payload = new BackupDownloaded(production, backup, file, downloadedAt);
        await PublishAsync(understudy, new($"BackupDownloaded:{backup}:{transferId}", nameof(BackupDownloaded), payload, false), cancellationToken);
        metrics.CountRun(production, "download", "taken");
    }

    /// <summary>
    /// Records what the catalog holds for the metrics.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <param name="lastBackups">The latest backup of each type.</param>
    /// <param name="healthy">Whether the latest run succeeded.</param>
    /// <param name="unclaimed">The number of databases no rule claims.</param>
    public void Observe(string production, IEnumerable<LastBackupStatus> lastBackups, bool healthy, int unclaimed) =>
        metrics.Observe(production, lastBackups, healthy, unclaimed);

    async Task PublishBackupAsync(Understudy understudy, CatalogEntry entry, CancellationToken cancellationToken)
    {
        var manifest = entry.Manifest;
        var id = BackupIdOf(entry);
        var payload = new UnderstudyBackupTaken(
            manifest.Production,
            id,
            manifest.EventStore ?? string.Empty,
            manifest.Namespace ?? string.Empty,
            manifest.TakenAt,
            manifest.Entries.Select(item => item.Type.ToString()).Distinct(StringComparer.Ordinal).ToList(),
            manifest.Entries.Sum(item => item.SizeBytes));

        await PublishAsync(understudy, new($"UnderstudyBackupTaken:{id}", nameof(UnderstudyBackupTaken), payload, false), cancellationToken);
        var files = new BackupFilesListed(manifest.Production, id, manifest.Entries.Select(item => item.File).ToList());
        await PublishAsync(understudy, new($"BackupFilesListed:{id}", nameof(BackupFilesListed), files, false), cancellationToken);
    }

    async Task PublishAsync(Understudy understudy, UnderstudyFact fact, CancellationToken cancellationToken)
    {
        foreach (var sink in sinks)
        {
            await sink.PublishAsync(understudy, fact, cancellationToken);
        }
    }
}
