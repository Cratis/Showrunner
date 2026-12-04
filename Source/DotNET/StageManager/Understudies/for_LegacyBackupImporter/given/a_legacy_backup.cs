// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Formats.Tar;
using System.IO.Compression;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Import;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter.given;

/// <summary>
/// A bucket holding the rolling script's archives, and a destination to import them into.
/// </summary>
public class a_legacy_backup : Specification
{
    protected static readonly DateTimeOffset _now = new(2026, 3, 15, 12, 30, 0, TimeSpan.Zero);

    protected InMemoryObjectStorage _legacy;
    protected InMemoryObjectStorage _destination;
    protected string _work;
    protected LegacyImportReport _report;

    void Establish()
    {
        _legacy = new();
        _destination = new();
        _work = Path.Combine(Path.GetTempPath(), $"import-spec-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_work);
    }

    void Destroy() => Directory.Delete(_work, true);

    /// <summary>
    /// Builds a script archive: a gzip-compressed tar of the named files.
    /// </summary>
    /// <param name="files">The files, as name and content.</param>
    /// <returns>The archive.</returns>
    protected static byte[] Archive(params (string Name, byte[] Content)[] files)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(content) });
            }
        }

        return output.ToArray();
    }

    /// <summary>
    /// Builds what mongodump writes: a gzip stream.
    /// </summary>
    /// <param name="text">What the dump holds.</param>
    /// <returns>The dump.</returns>
    protected static byte[] Dump(string text)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(System.Text.Encoding.UTF8.GetBytes(text));
        }

        return output.ToArray();
    }

    protected Task Import(RetentionPolicy? retention = null, string databasePrefix = "") =>
        ImportAsync(retention ?? new RetentionPolicy(), databasePrefix);

    async Task ImportAsync(RetentionPolicy retention, string databasePrefix) =>
        _report = await new LegacyBackupImporter(_legacy, _destination, _work, new FixedTimeProvider(_now), NullLogger<LegacyBackupImporter>.Instance)
            .ImportAsync("studio", databasePrefix, retention, CancellationToken.None);

    protected BackupManifest ManifestAt(string? eventStore, string? @namespace, DateTimeOffset takenAt)
    {
        using var stream = new MemoryStream(_destination.ContentOf(BackupLayout.ManifestKey(BackupLayout.RunPrefix("studio", eventStore, @namespace, takenAt))));
        return BackupManifest.FromJson(stream);
    }
}
#endif
