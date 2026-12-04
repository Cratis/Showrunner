// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_LegacyBackupImporter;

public class when_importing_twice : a_legacy_backup
{
    int _writesAfterTheFirst;

    void Establish() => _legacy.Seed("Studio/2026/hour-11.tgz", Archive(("Studio.archive.gz", Dump("read models"))), new DateTimeOffset(2026, 3, 15, 11, 0, 7, TimeSpan.Zero));

    async Task Because()
    {
        await Import();
        _writesAfterTheFirst = _destination.Writes.Count;
        await Import();
    }

    [Fact] void should_find_the_run_already_there() => _report.AlreadyImported.ShouldEqual(1);
    [Fact] void should_import_nothing_the_second_time() => _report.Imported.ShouldEqual(0);
    [Fact] void should_write_nothing_the_second_time() => _destination.Writes.Count.ShouldEqual(_writesAfterTheFirst);
}
#endif
