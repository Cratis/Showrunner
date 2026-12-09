// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupCatalog;

public class when_finding_one_backup : Specification
{
    static readonly DateTimeOffset _taken = new(2026, 3, 15, 10, 30, 0, TimeSpan.Zero);

    InMemoryObjectStorage _storage;
    string _id;
    CatalogEntry? _found;
    CatalogEntry? _inAnotherProduction;
    CatalogEntry? _unknown;
    CatalogEntry? _climbing;

    void Establish()
    {
        _storage = new();
        SeededBackups.Run(_storage, "ledger", "Studio", "acme", _taken, BackupType.Events);
        SeededBackups.Run(_storage, "other", "Studio", "acme", _taken, BackupType.Events);
        _id = BackupLayout.RunPrefix("ledger", "Studio", "acme", _taken).TrimEnd('/');
    }

    async Task Because()
    {
        var catalog = new BackupCatalog(_storage);
        _found = await catalog.FindAsync("ledger", _id, CancellationToken.None);
        _inAnotherProduction = await catalog.FindAsync("ledger", BackupLayout.RunPrefix("other", "Studio", "acme", _taken).TrimEnd('/'), CancellationToken.None);
        _unknown = await catalog.FindAsync("ledger", BackupLayout.RunPrefix("ledger", "Studio", "acme", _taken.AddDays(-1)).TrimEnd('/'), CancellationToken.None);
        _climbing = await catalog.FindAsync("ledger", "ledger/../other/Studio/acme", CancellationToken.None);
    }

    [Fact] void should_find_the_backup_from_its_manifest() => _found!.Manifest.TakenAt.ShouldEqual(_taken);
    [Fact] void should_say_where_its_files_are() => _found!.RunPrefix.ShouldEqual($"{_id}/");
    [Fact] void should_not_find_a_backup_of_another_production() => _inAnotherProduction.ShouldBeNull();
    [Fact] void should_not_find_a_backup_that_has_no_manifest() => _unknown.ShouldBeNull();
    [Fact] void should_not_follow_a_name_out_of_the_production() => _climbing.ShouldBeNull();
}
#endif
