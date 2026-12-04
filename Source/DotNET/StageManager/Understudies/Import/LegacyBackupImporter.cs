// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Discovery;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.Import;

/// <summary>
/// Brings the archives of the rolling backup script that preceded the Understudy into the Understudy's own layout, so they are listed, downloadable and restorable
/// beside the backups the Understudy takes, and so they prove that the new system works on the data the old one kept.
/// </summary>
/// <remarks>
/// The import only copies. Nothing in the legacy storage is changed or deleted. Each archive is unpacked, every database dump in it is checked to be a complete gzip
/// stream, written to the destination, read back and compared by SHA-256, and only then is the manifest of its run written, so an interrupted import leaves no
/// backup that looks complete. A run whose manifest already exists is not written again, so the import can be run any number of times. Only the backups the retention
/// policy would keep are imported, because the pruner would remove the rest on its first pass. A <c>vault-keys.json</c> in a legacy archive holds keys in clear text
/// and is never copied.
/// </remarks>
/// <param name="legacy">The storage holding the archives of the rolling script.</param>
/// <param name="destination">The storage of the Understudy, confined to its prefix.</param>
/// <param name="workDirectory">The directory an archive is unpacked into.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
public class LegacyBackupImporter(IObjectStorage legacy, IObjectStorage destination, string workDirectory, TimeProvider time, ILogger<LegacyBackupImporter> logger)
{
    /// <summary>
    /// The Chronicle version an imported manifest carries, which is how an imported backup is told from one the Understudy took.
    /// </summary>
    public const string ImportedVersion = "legacy-import";

    const string DumpSuffix = ".archive.gz";
    const string KeysFileName = "vault-keys.json";

    /// <summary>
    /// Imports the archives.
    /// </summary>
    /// <param name="production">The name of the Production they are imported as.</param>
    /// <param name="databasePrefix">The prefix Chronicle gives its databases, which is removed to read their names.</param>
    /// <param name="retention">The retention policy of the Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What the import did.</returns>
    public async Task<LegacyImportReport> ImportAsync(string production, string databasePrefix, RetentionPolicy retention, CancellationToken cancellationToken)
    {
        var archives = new List<(LegacyArchiveName Name, StoredObject Object)>();
        await foreach (var item in legacy.ListAsync(string.Empty, cancellationToken))
        {
            if (LegacyArchiveName.From(item.Key) is { } name)
            {
                archives.Add((name, item));
            }
        }

        var now = time.GetUtcNow();
        var imported = 0;
        var already = 0;
        var notKept = 0;
        var keyFiles = 0;
        var problems = new List<string>();
        foreach (var scope in archives.GroupBy(archive => archive.Name.Scope, StringComparer.Ordinal))
        {
            var ordered = scope.OrderBy(archive => archive.Object.LastModified).ToList();
            var verdicts = retention.Evaluate([.. ordered.Select(archive => Truncate(archive.Object.LastModified))], now);
            for (var index = 0; index < ordered.Count; index++)
            {
                if (!verdicts[index].Keep)
                {
                    notKept++;
                    continue;
                }

                var (name, item) = ordered[index];
                try
                {
                    var outcome = await ImportArchiveAsync(production, databasePrefix, retention, item, cancellationToken);
                    imported += outcome.Imported;
                    already += outcome.Already;
                    keyFiles += outcome.KeyFiles;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LegacyArchiveNotImported(name.Scope, name.Slot, exception.GetType().Name, exception.Message);
                    problems.Add($"{item.Key}: {exception.GetType().Name}");
                }
            }
        }

        logger.LegacyImportFinished(production, imported, already, notKept, problems.Count);
        return new(imported, already, notKept, keyFiles, problems);
    }

    static DateTimeOffset Truncate(DateTimeOffset moment) => new(moment.Year, moment.Month, moment.Day, moment.Hour, moment.Minute, moment.Second, TimeSpan.Zero);

    static async Task<string> Sha256OfAsync(Stream content, CancellationToken cancellationToken) =>
        Convert.ToHexStringLower(await SHA256.HashDataAsync(content, cancellationToken));

    static async Task EnsureCompleteGzipAsync(string path, CancellationToken cancellationToken)
    {
        await using var file = File.OpenRead(path);
        await using var gzip = new GZipStream(file, CompressionMode.Decompress);
        await gzip.CopyToAsync(Stream.Null, cancellationToken);
    }

    async Task<(int Imported, int Already, int KeyFiles)> ImportArchiveAsync(string production, string databasePrefix, RetentionPolicy retention, StoredObject item, CancellationToken cancellationToken)
    {
        var takenAt = Truncate(item.LastModified);
        var work = Path.Combine(workDirectory, $"import-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            var (dumps, keyFiles) = await UnpackAsync(item.Key, work, cancellationToken);
            var runs = dumps
                .Select(dump =>
                {
                    var name = dump.Database.StartsWith(databasePrefix, StringComparison.Ordinal) ? dump.Database[databasePrefix.Length..] : dump.Database;
                    var (type, eventStore, @namespace) = LegacyDatabaseNames.Classify(name);
                    return (Dump: dump, Plan: new PlannedBackup(type, eventStore, @namespace, dump.Database, true));
                })
                .GroupBy(pair => (pair.Plan.EventStore, pair.Plan.Namespace));

            var imported = 0;
            var already = 0;
            foreach (var run in runs)
            {
                var runPrefix = BackupLayout.RunPrefix(production, run.Key.EventStore, run.Key.Namespace, takenAt);
                if (await destination.OpenReadAsync(BackupLayout.ManifestKey(runPrefix), cancellationToken) is { } existing)
                {
                    await existing.DisposeAsync();
                    already++;
                    continue;
                }

                await WriteRunAsync(production, run.Key.EventStore, run.Key.Namespace, takenAt, runPrefix, retention, [.. run], cancellationToken);
                imported++;
            }

            return (imported, already, keyFiles);
        }
        finally
        {
            Directory.Delete(work, true);
        }
    }

    async Task<(List<UnpackedDump> Dumps, int KeyFiles)> UnpackAsync(string key, string work, CancellationToken cancellationToken)
    {
        var dumps = new List<UnpackedDump>();
        var keyFiles = 0;
        await using var source = await legacy.OpenReadAsync(key, cancellationToken) ?? throw new FileNotFoundException("The legacy archive is gone.", key);
        await using var gzip = new GZipStream(source, CompressionMode.Decompress);
        await using var tar = new TarReader(gzip);
        while (await tar.GetNextEntryAsync(copyData: false, cancellationToken) is { } entry)
        {
            var name = entry.Name.StartsWith("./", StringComparison.Ordinal) ? entry.Name[2..] : entry.Name;
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) || name.Contains('/', StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(name, KeysFileName, StringComparison.Ordinal))
            {
                keyFiles++;
                continue;
            }

            if (!name.EndsWith(DumpSuffix, StringComparison.Ordinal) || entry.DataStream is null)
            {
                continue;
            }

            var path = Path.Combine(work, $"{dumps.Count}{DumpSuffix}");
            await using (var target = File.Create(path))
            {
                await entry.DataStream.CopyToAsync(target, cancellationToken);
            }

            await EnsureCompleteGzipAsync(path, cancellationToken);
            dumps.Add(new(name[..^DumpSuffix.Length], path));
        }

        if (dumps.Count == 0)
        {
            throw new InvalidDataException("The legacy archive holds no database dump.");
        }

        return (dumps, keyFiles);
    }

    async Task WriteRunAsync(
        string production,
        string? eventStore,
        string? @namespace,
        DateTimeOffset takenAt,
        string runPrefix,
        RetentionPolicy retention,
        IReadOnlyList<(UnpackedDump Dump, PlannedBackup Plan)> members,
        CancellationToken cancellationToken)
    {
        var written = new List<string>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            var entries = new List<ManifestEntry>();
            foreach (var (dump, plan) in members.OrderBy(member => member.Plan.Type).ThenBy(member => member.Dump.Database, StringComparer.Ordinal))
            {
                // Two dumps that would share a file name keep their own by being declared databases, which are named by their database.
                var type = plan.Type;
                var file = DataBackupJob.FileNameOf(plan);
                if (!names.Add(file))
                {
                    type = BackupType.Database;
                    file = DataBackupJob.FileNameOf(plan with { Type = type });
                    names.Add(file);
                }

                string checksum;
                long size;
                await using (var content = File.OpenRead(dump.Path))
                {
                    size = content.Length;
                    checksum = await Sha256OfAsync(content, cancellationToken);
                    content.Position = 0;
                    await destination.PutAsync(runPrefix + file, content, cancellationToken);
                    written.Add(runPrefix + file);
                }

                await using (var back = await destination.OpenReadAsync(runPrefix + file, cancellationToken) ?? throw new InvalidDataException($"'{file}' was not there after it was written."))
                {
                    if (!string.Equals(await Sha256OfAsync(back, cancellationToken), checksum, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException($"'{file}' did not read back as it was written.");
                    }
                }

                entries.Add(new(type, dump.Database, file, size, checksum));
            }

            var manifest = new BackupManifest(BackupManifest.CurrentSchemaVersion, production, eventStore, @namespace, takenAt, ImportedVersion, retention, entries);
            await using var json = new MemoryStream(manifest.ToJson());
            await destination.PutAsync(BackupLayout.ManifestKey(runPrefix), json, cancellationToken);
        }
        catch
        {
            // Never a half-imported backup: what was written is removed and the manifest was never written.
            foreach (var key in written)
            {
                await destination.DeleteAsync(key, CancellationToken.None);
            }

            throw;
        }
    }

    sealed record UnpackedDump(string Database, string Path);
}
