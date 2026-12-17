// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.Understudy.Contracts.Backups;
using Cratis.Showrunner.Understudy.Contracts.Rehearsals;
using Cratis.Showrunner.Understudy.Contracts.Restores;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Publishes public facts about backups, restores and rehearsals to every sink and counts them.
/// Stable fact ids make redelivery safe for consumers; the caller tracks successful reports to avoid counting them again.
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
    /// Reports that a restore completed.
    /// </summary>
    /// <param name="understudy">The Understudy named by the restore's <c>UnderstudyRef</c>.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="operationId">The Restore resource name, which must stay the same on retries.</param>
    /// <param name="backupId">The backup id in <c>{production}/{eventStore}/{namespace}/{takenAt}</c> form. The outbox routes by its event store.</param>
    /// <param name="completedAt">When the restore completed.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published and counted.</returns>
    /// <remarks>
    /// Retry until the call succeeds, then record in the resource's status that it was reported.
    /// The sinks deduplicate the fact, but a repeated successful call counts it again.
    /// </remarks>
    public async Task RestoreCompletedAsync(Understudy understudy, string production, string operationId, string backupId, DateTimeOffset completedAt, CancellationToken cancellationToken)
    {
        var payload = new RestoreCompleted(production, operationId, backupId, completedAt);
        await PublishAsync(understudy, new($"RestoreCompleted:{operationId}", nameof(RestoreCompleted), payload, false), cancellationToken);
        metrics.CountRestore(production, "completed");
    }

    /// <summary>
    /// Reports that a restore failed.
    /// </summary>
    /// <param name="understudy">The Understudy named by the restore's <c>UnderstudyRef</c>.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="operationId">The Restore resource name, which must stay the same on retries.</param>
    /// <param name="backupId">The backup id in <c>{production}/{eventStore}/{namespace}/{takenAt}</c> form. The outbox routes by its event store.</param>
    /// <param name="failedAt">When the restore failed.</param>
    /// <param name="reason">Why it failed, without any secret value.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published and counted.</returns>
    /// <remarks>
    /// Retry until the call succeeds, then record in the resource's status that it was reported.
    /// The sinks deduplicate the fact, but a repeated successful call counts it again.
    /// </remarks>
    public async Task RestoreFailedAsync(Understudy understudy, string production, string operationId, string backupId, DateTimeOffset failedAt, string reason, CancellationToken cancellationToken)
    {
        var payload = new RestoreFailed(production, operationId, backupId, failedAt, reason);
        await PublishAsync(understudy, new($"RestoreFailed:{operationId}", nameof(RestoreFailed), payload, true), cancellationToken);
        metrics.CountRestore(production, "failed");
    }

    /// <summary>
    /// Reports that a rehearsal passed.
    /// </summary>
    /// <param name="understudy">The Understudy named by the rehearsal's <c>UnderstudyRef</c>.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="operationId">The rehearsal run's job name, which must stay the same on retries.</param>
    /// <param name="backupId">The backup id in <c>{production}/{eventStore}/{namespace}/{takenAt}</c> form. The outbox routes by its event store.</param>
    /// <param name="passedAt">When the rehearsal passed.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published and counted.</returns>
    /// <remarks>
    /// Retry until the call succeeds, then record in the resource's status that it was reported.
    /// The sinks deduplicate the fact, but a repeated successful call counts it again.
    /// </remarks>
    public async Task RehearsalPassedAsync(Understudy understudy, string production, string operationId, string backupId, DateTimeOffset passedAt, CancellationToken cancellationToken)
    {
        var payload = new RehearsalPassed(production, operationId, backupId, passedAt);
        await PublishAsync(understudy, new($"RehearsalPassed:{operationId}", nameof(RehearsalPassed), payload, false), cancellationToken);
        metrics.CountRehearsal(production, true);
    }

    /// <summary>
    /// Reports that a rehearsal failed.
    /// </summary>
    /// <param name="understudy">The Understudy named by the rehearsal's <c>UnderstudyRef</c>.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="operationId">The rehearsal run's job name, which must stay the same on retries.</param>
    /// <param name="backupId">The backup id in <c>{production}/{eventStore}/{namespace}/{takenAt}</c> form. The outbox routes by its event store.</param>
    /// <param name="failedAt">When the rehearsal failed.</param>
    /// <param name="reason">Why it failed, without any secret value.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the fact is published and counted.</returns>
    /// <remarks>
    /// Retry until the call succeeds, then record in the resource's status that it was reported.
    /// The sinks deduplicate the fact, but a repeated successful call counts it again.
    /// </remarks>
    public async Task RehearsalFailedAsync(Understudy understudy, string production, string operationId, string backupId, DateTimeOffset failedAt, string reason, CancellationToken cancellationToken)
    {
        var payload = new RehearsalFailed(production, operationId, backupId, failedAt, reason);
        await PublishAsync(understudy, new($"RehearsalFailed:{operationId}", nameof(RehearsalFailed), payload, true), cancellationToken);
        metrics.CountRehearsal(production, false);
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
