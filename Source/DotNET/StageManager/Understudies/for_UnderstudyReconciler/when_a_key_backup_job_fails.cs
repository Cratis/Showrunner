// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

[PerFactSpecificationLifecycle]
public class when_a_key_backup_job_fails : an_understudy_reconciliation
{
    [Theory]
    [InlineData(UnderstudyJobKinds.Keys, "PodFailurePolicy", "VaultAccessDenied")]
    [InlineData(UnderstudyJobKinds.Keys, "BackoffLimitExceeded", "LatestRunFailed")]
    [InlineData(UnderstudyJobKinds.VaultSnapshot, "PodFailurePolicy", "NoBackupYet")]
    public async Task should_report_the_failure_in_the_status_and_fact(string kind, string jobReason, string healthReason)
    {
        var job = Job("ledger-backups-run-2", kind, false, _now.AddMinutes(-10), _now.AddMinutes(-8));
        var failed = job.Status.Conditions.Single();
        failed.Reason = jobReason;
        failed.Message = "untrusted-job-detail";
        _cluster.Jobs.Add(job);

        await Reconcile();
        await Reconcile();

        var condition = Condition(UnderstudyConditions.BackupsHealthy);
        condition.Status.ShouldEqual("False");
        condition.Reason.ShouldEqual(healthReason);
        var fact = _sink.Payloads<BackupFailed>().Single();
        if (healthReason == "VaultAccessDenied")
        {
            condition.Message.ShouldContain("valid and has not expired");
            condition.Message.ShouldContain("list on secret/metadata/ and secret/metadata/*");
            condition.Message.ShouldContain("read on secret/data/*");
            condition.Message.ShouldContain("keys-and-erasure.md");
            condition.Message.ShouldNotContain("untrusted-job-detail");
            fact.Reason.ShouldEqual(condition.Message);
        }
        else
        {
            if (kind == UnderstudyJobKinds.Keys)
            {
                condition.Message.ShouldContain("The latest backup run failed.");
            }

            condition.Message.ShouldNotContain("secret/metadata/");
            fact.Reason.ShouldContain(jobReason);
            fact.Reason.ShouldNotContain("secret/metadata/");
        }
    }

    [Fact]
    public async Task should_not_report_before_the_keys_job_has_its_terminal_reason()
    {
        var job = Job("ledger-backups-keys-2", UnderstudyJobKinds.Keys, false, _now.AddMinutes(-10), _now.AddMinutes(-8));
        var failed = job.Status.Conditions.Single();
        job.Status.Conditions = [];
        _cluster.Jobs.Add(job);

        await Reconcile();
        _sink.Payloads<BackupFailed>().ShouldBeEmpty();

        failed.Reason = "PodFailurePolicy";
        job.Status.Conditions = [failed];
        await Reconcile();

        _sink.Payloads<BackupFailed>().Single().Reason.ShouldContain("read on secret/data/*");
    }
}
#endif
