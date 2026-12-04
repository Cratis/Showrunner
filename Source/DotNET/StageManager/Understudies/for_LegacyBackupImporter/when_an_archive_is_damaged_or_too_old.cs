// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter;

public class when_an_archive_is_damaged_or_too_old : a_legacy_backup
{
    void Establish()
    {
        // A dump whose checksum no longer matches its content: a gzip stream the restore would refuse.
        var damaged = Dump(string.Concat(Enumerable.Repeat("events ", 500)));
        damaged[^6] ^= 0xFF;
        _legacy.Seed("Studio/2026/hour-11.tgz", Archive(("Studio+es+Default.archive.gz", damaged)), _now.AddHours(-1));
        _legacy.Seed("Billing/2026/hour-11.tgz", Archive(("Billing.archive.gz", Dump("read models"))), _now.AddHours(-1));

        // Thirty-six days is past the maximum age, and no tier keeps it, so the pruner would remove it on its first pass.
        _legacy.Seed("Orders/2026/day-mon.tgz", Archive(("Orders.archive.gz", Dump("read models"))), _now.AddDays(-36));
    }

    async Task Because() => await Import();

    [Fact] void should_report_the_damaged_archive_as_a_problem() => _report.Problems.ShouldContainOnly(["Studio/2026/hour-11.tgz: InvalidDataException"]);
    [Fact] void should_not_succeed() => _report.Succeeded.ShouldBeFalse();
    [Fact] void should_leave_nothing_of_the_damaged_archive() => _destination.Keys.Any(key => key.StartsWith("studio/Studio/", StringComparison.Ordinal)).ShouldBeFalse();
    [Fact] void should_still_import_the_others() => _report.Imported.ShouldEqual(1);
    [Fact] void should_not_import_what_retention_would_remove() => _report.NotKept.ShouldEqual(1);
    [Fact] void should_leave_the_old_archive_where_it_is() => _legacy.Has("Orders/2026/day-mon.tgz").ShouldBeTrue();
}
#endif
