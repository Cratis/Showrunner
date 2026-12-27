// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_the_vault_mount_is_empty : a_vault_with_keys
{
    DateTimeOffset _previous;

    void Establish()
    {
        _vault.Secrets.Clear();
        _previous = _now.AddDays(-36);
        SeededBackups.Run(_storage, _configuration.Production, "Studio", "acme", _previous, BackupType.Keys);
    }

    async Task Because() => await Run();

    [Fact] void should_not_write_empty_backups() => _result.Taken.ShouldBeEmpty();
    [Fact] void should_leave_the_previous_backup_in_storage() => _storage.Has(BackupLayout.ManifestKey(BackupLayout.RunPrefix(_configuration.Production, "Studio", "acme", _previous))).ShouldBeTrue();
    [Fact] void should_fail_the_run() => _result.Succeeded.ShouldBeFalse();
    [Fact] void should_report_a_mount_level_failure() => _result.Failed.ShouldContain(failure => failure.EventStore == null && failure.Namespace == null && failure.Reason.Length > 0);
}
#endif
