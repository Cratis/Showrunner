// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter.given;
using Cratis.Showrunner.StageManager.Understudies.Import;

namespace Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter;

public class when_importing_the_archives_of_the_rolling_script : a_legacy_backup
{
    static readonly DateTimeOffset _slot = new(2026, 3, 15, 11, 0, 7, TimeSpan.Zero);

    byte[] _readModels;
    byte[] _events;
    byte[] _eventStore;
    string _legacyKey;

    void Establish()
    {
        _readModels = Dump("read models");
        _events = Dump("events");
        _eventStore = Dump("event store");
        _legacyKey = "Studio/2026/hour-11.tgz";

        // Besides the dumps the script puts keys in clear text in an archive it has not cleaned yet, and leaves sidecars, partial files and state beside the archives.
        _legacy.Seed(_legacyKey, Archive(("Studio.archive.gz", _readModels), ("Studio+es+Default.archive.gz", _events), ("Studio+es.archive.gz", _eventStore), ("vault-keys.json", [1, 2, 3])), _slot);
        _legacy.Seed("Studio/2026/hour-11.vault.json", [1], _slot);
        _legacy.Seed("Studio/2026/hour-10.tgz.partial", [1], _slot);
        _legacy.Seed(".backup-writer/owner", [1], _slot);
    }

    async Task Because() => await Import();

    [Fact] void should_import_a_run_per_event_store_and_namespace() => _report.Imported.ShouldEqual(2);
    [Fact] void should_succeed() => _report.Succeeded.ShouldBeTrue();
    [Fact] void should_mark_the_run_as_imported() => ManifestAt("Studio", "Default", _slot).ChronicleVersion.ShouldEqual(LegacyBackupImporter.ImportedVersion);
    [Fact] void should_take_the_time_the_script_wrote_the_archive() => ManifestAt("Studio", "Default", _slot).TakenAt.ShouldEqual(_slot);
    [Fact] void should_name_the_read_models_and_events_of_the_namespace() => ManifestAt("Studio", "Default", _slot).Entries.Select(entry => (entry.Type, entry.Database)).ShouldContainOnly([(BackupType.Events, "Studio+es+Default"), (BackupType.ReadModels, "Studio")]);
    [Fact] void should_name_the_shared_event_store_of_the_store() => ManifestAt("Studio", null, _slot).Entries.Select(entry => entry.Type).ShouldContainOnly([BackupType.EventStore]);
    [Fact] void should_copy_the_dump_unchanged() => _destination.ContentOf(BackupLayout.RunPrefix("studio", "Studio", "Default", _slot) + "ReadModels.archive.gz").ShouldEqual(_readModels);
    [Fact] void should_record_the_checksum_of_what_it_copied() => ManifestAt("Studio", "Default", _slot).Entries.Single(entry => entry.Type == BackupType.ReadModels).Sha256.ShouldEqual(Convert.ToHexStringLower(SHA256.HashData(_readModels)));
    [Fact] void should_never_copy_keys_in_clear_text() => _destination.Keys.Any(key => key.Contains("vault-keys", StringComparison.Ordinal)).ShouldBeFalse();
    [Fact] void should_say_it_found_keys_and_left_them() => _report.KeyFilesSkipped.ShouldEqual(1);
    [Fact] void should_change_nothing_in_the_legacy_storage() => (_legacy.Writes.Count + _legacy.Deletes.Count).ShouldEqual(0);
}
#endif
