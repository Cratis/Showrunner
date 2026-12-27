// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Jobs;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyJobRunner;

public class when_a_key_backup_fails : Specification
{
    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 1)]
    public void should_return_the_exit_code_for_the_failure(bool vaultAccessDenied, int expected)
    {
        var failure = new BackupFailure("Studio", "acme", "The keys could not be backed up.") { VaultAccessDenied = vaultAccessDenied };
        var result = new KeyBackupResult([], [failure], null, new(0, 0, 0));

        UnderstudyJobRunner.KeyBackupExitCode(result).ShouldEqual(expected);
    }
}
#endif
