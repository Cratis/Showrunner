// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.for_PrefixedObjectStorage;

public class when_pruning_a_bucket_shared_with_other_backups : Specification
{
    static readonly DateTimeOffset _now = new(2026, 3, 15, 12, 30, 0, TimeSpan.Zero);

    InMemoryObjectStorage _bucket;
    PrefixedObjectStorage _storage;
    string _legacyHourly;
    string _legacyYearly;
    string _legacyDeepFile;
    string _ownOrphan;

    void Establish()
    {
        _bucket = new();

        // Backups made another way: rolling slots of the same service name as the Production, some of them deep enough to look like a run.
        _legacyHourly = "ledger/acme/2026/hour-03.tgz";
        _legacyYearly = "ledger/2024.tgz";
        _legacyDeepFile = BackupLayout.RunPrefix("ledger", "Studio", "acme", _now.AddDays(-400)) + "Events.archive.gz";
        _bucket.Seed(_legacyHourly, [1], _now.AddDays(-400));
        _bucket.Seed(_legacyYearly, [1], _now.AddDays(-800));
        _bucket.Seed(_legacyDeepFile, [1], _now.AddDays(-400));

        _ownOrphan = "understudy/" + BackupLayout.RunPrefix("ledger", "Studio", "acme", _now.AddDays(-3)) + "Events.archive.gz";
        _bucket.Seed(_ownOrphan, [1], _now.AddDays(-3));
        _storage = new(_bucket, "understudy");
    }

    async Task Because() => await new BackupPruner(_storage, new BackupCatalog(_storage)).PruneAsync("ledger", new RetentionPolicy(), _now, CancellationToken.None);

    [Fact] void should_clean_up_what_the_understudy_owns() => _bucket.Has(_ownOrphan).ShouldBeFalse();
    [Fact] void should_leave_a_rolling_slot_of_another_system() => _bucket.Has(_legacyHourly).ShouldBeTrue();
    [Fact] void should_leave_a_yearly_archive_of_another_system() => _bucket.Has(_legacyYearly).ShouldBeTrue();
    [Fact] void should_leave_a_file_that_only_looks_like_a_run() => _bucket.Has(_legacyDeepFile).ShouldBeTrue();
}
#endif
