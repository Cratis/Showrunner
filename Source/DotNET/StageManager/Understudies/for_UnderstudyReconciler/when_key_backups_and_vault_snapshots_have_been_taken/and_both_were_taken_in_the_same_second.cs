// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.when_key_backups_and_vault_snapshots_have_been_taken;

public class and_both_were_taken_in_the_same_second : given.an_understudy_with_a_vault
{
    void Establish()
    {
        var takenAt = _now.AddMinutes(-25);
        SeededBackups.Run(Keys, "ledger", null, null, takenAt, BackupType.Keys);
        SeededBackups.Run(Keys, "ledger", null, null, takenAt, BackupType.VaultSnapshot);
        _cluster.Jobs.Add(Job("keys", UnderstudyJobKinds.Keys, true, takenAt, takenAt.AddMinutes(1)));
        _cluster.Jobs.Add(Job("snapshot", UnderstudyJobKinds.VaultSnapshot, true, takenAt, takenAt.AddMinutes(1)));
    }

    async Task Because() => await Reconcile();

    [Fact]
    public void should_report_each_run_once() =>
        _sink.Payloads<UnderstudyBackupTaken>().Select(backup => backup.Types.Single()).ShouldContainOnly(["Keys", "VaultSnapshot"]);
}
#endif
