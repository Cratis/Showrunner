// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.when_key_backups_and_vault_snapshots_have_been_taken;

public class and_the_snapshot_is_newer : given.an_understudy_with_a_vault
{
    DateTimeOffset _keysAt;
    DateTimeOffset _snapshotAt;

    void Establish()
    {
        _keysAt = _now.AddMinutes(-30);
        _snapshotAt = _now.AddMinutes(-25);
        SeededBackups.Run(Keys, "ledger", null, null, _keysAt, BackupType.Keys);
        SeededBackups.Run(Keys, "ledger", null, null, _snapshotAt, BackupType.VaultSnapshot);
    }

    async Task Because() => await Reconcile();

    [Fact]
    public void should_report_the_latest_of_both_types() =>
        _understudy.Status.LastBackups.Select(backup => (backup.Type, backup.TakenAt))
            .ShouldContainOnly([(BackupType.Keys, _keysAt), (BackupType.VaultSnapshot, _snapshotAt)]);
}
#endif
