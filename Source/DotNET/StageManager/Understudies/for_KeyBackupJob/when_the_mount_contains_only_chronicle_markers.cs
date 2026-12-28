// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_the_mount_contains_only_chronicle_markers : a_vault_with_keys
{
    IReadOnlyList<string> _paths;

    void Establish()
    {
        _vault.Secrets.Clear();
        _vault.Secrets[string.Empty] =
        [
            new() { Path = "~layout", Data = new Dictionary<string, string> { ["format"] = "k1" } },
            new() { Path = "k1/~migration-lock", Data = new Dictionary<string, string> { ["owner"] = "migration" } }
        ];
    }

    async Task Because()
    {
        await Run();
        var catalog = await new BackupCatalog(_storage).ListAsync(_configuration.Production, _configuration.Retention, _now, CancellationToken.None);
        var extra = catalog.Single(entry => entry.Manifest.EventStore is null);
        using var contents = JsonDocument.Parse(Decrypt(_storage.ContentOf(extra.RunPrefix + KeyBackupJob.KeysFile)));
        _paths = [.. contents.RootElement.GetProperty("secrets").EnumerateArray().Select(secret => secret.GetProperty("path").GetString()!)];
    }

    [Fact] void should_fail_the_run() => _result.Succeeded.ShouldBeFalse();

    [Fact] void should_keep_the_markers_in_an_encrypted_backup_without_empty_namespace_backups()
    {
        _result.Taken.Single().EventStore.ShouldBeNull();
        _paths.ShouldContainOnly(["~layout", "k1/~migration-lock"]);
    }
}
#endif
