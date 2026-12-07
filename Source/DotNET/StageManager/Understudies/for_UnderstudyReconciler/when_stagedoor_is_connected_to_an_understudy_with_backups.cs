// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

public class when_stagedoor_is_connected_to_an_understudy_with_backups : an_understudy_reconciliation
{
    int _afterTheFirstPass;
    int _afterTheSecondPass;

    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.Reporting = new() { Stagedoor = new() { Endpoint = "https://direct.example" } };
        return spec;
    }

    void Establish()
    {
        SeededBackups.Run(Data, "ledger", "Studio", "acme", _now.AddDays(-1), BackupType.Events);
        SeededBackups.Run(Data, "ledger", "Studio", "acme", _now.AddHours(-2), BackupType.Events, BackupType.ReadModels);
        SeededBackups.Run(Data, "ledger", "Studio", "acme", _now.AddHours(-1), BackupType.Events);
    }

    async Task Because()
    {
        await Reconcile();
        _afterTheFirstPass = _sink.Facts.Count;
        await Reconcile();
        _afterTheSecondPass = _sink.Facts.Count;
    }

    [Fact] void should_report_every_backup_that_already_exists() => _sink.Payloads<UnderstudyBackupTaken>().Count().ShouldEqual(3);
    [Fact] void should_list_the_files_of_each() => _sink.Payloads<BackupFilesListed>().Count().ShouldEqual(3);
    [Fact] void should_not_report_them_again_on_the_next_pass() => _afterTheSecondPass.ShouldEqual(_afterTheFirstPass);
    [Fact] void should_remember_where_the_history_went() => _understudy.Status.HistoryReportedTo.ShouldEqual("https://direct.example");
}
#endif
