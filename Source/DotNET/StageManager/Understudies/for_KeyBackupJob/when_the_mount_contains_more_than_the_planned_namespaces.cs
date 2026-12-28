// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_the_mount_contains_more_than_the_planned_namespaces : a_vault_with_keys
{
    StubHttpHandler _handler;
    IReadOnlyList<CatalogEntry> _productionBackups;

    void Establish()
    {
        _handler = new();
        _handler.Json["/v1/secret/metadata/"] = """{"data":{"keys":["k1/","Studio/","~layout"]}}""";
        _handler.Json["/v1/secret/metadata/Studio"] = """{"data":{"keys":["acme/","acme2/"]}}""";
        _handler.Json["/v1/secret/metadata/Studio/acme"] = """{"data":{"keys":["1"]}}""";
        _handler.Json["/v1/secret/metadata/Studio/acme2"] = """{"data":{"keys":["2", "erased"]}}""";
        _handler.Json["/v1/secret/data/Studio/acme2/erased"] = """{"data":{"metadata":{"deletion_time":"2026-03-15T01:00:00Z"}}}""";
        _handler.Status["/v1/secret/data/Studio/acme2/erased"] = HttpStatusCode.NotFound;
        _handler.Json["/v1/secret/metadata/k1"] = """{"data":{"keys":["~internal/","Studio/","Other/"]}}""";
        _handler.Json["/v1/secret/metadata/k1/Studio"] = """{"data":{"keys":["acme/"]}}""";
        _handler.Json["/v1/secret/metadata/k1/Studio/acme"] = """{"data":{"keys":["1"]}}""";
        _handler.Json["/v1/secret/metadata/k1/Other"] = """{"data":{"keys":["hidden/"]}}""";
        _handler.Json["/v1/secret/metadata/k1/Other/hidden"] = """{"data":{"keys":["3"]}}""";
        _handler.Json["/v1/secret/metadata/k1/~internal"] = """{"data":{"keys":["Studio/"]}}""";
        _handler.Json["/v1/secret/metadata/k1/~internal/Studio"] = """{"data":{"keys":["federation"]}}""";
        _handler.Json["/v1/secret/data/Studio/acme/1"] = """{"data":{"data":{"key":"planned-legacy"}}}""";
        _handler.Json["/v1/secret/data/k1/Studio/acme/1"] = """{"data":{"data":{"key":"planned-current"}}}""";
        _handler.Json["/v1/secret/data/Studio/acme2/2"] = """{"data":{"data":{"key":"similar-namespace"}}}""";
        _handler.Json["/v1/secret/data/k1/Other/hidden/3"] = """{"data":{"data":{"key":"unlisted-store"}}}""";
        _handler.Json["/v1/secret/data/k1/~internal/Studio/federation"] = """{"data":{"data":{"key":"federation-secret"}}}""";
        _handler.Json["/v1/secret/data/~layout"] = """{"data":{"data":{"format":"k1"}}}""";
        _handler.Binary["/v1/sys/storage/raft/snapshot"] = [1, 2, 3];
    }

    async Task Because()
    {
        using var reader = new VaultHttpKeyReader(new HttpClient(_handler) { BaseAddress = new Uri("https://vault.example:8200") }, "test-token");
        var job = Job(new FakeChronicleDirectory(new([new("Studio", ["acme", "empty"])])), reader);
        await job.SnapshotAsync(_configuration, CancellationToken.None);
        _result = await job.RunAsync(_configuration, CancellationToken.None);
        var catalog = await new BackupCatalog(_storage).ListAsync(_configuration.Production, _configuration.Retention, _now, CancellationToken.None);
        _productionBackups = [.. catalog.Where(entry => entry.Manifest.EventStore is null && entry.Manifest.Namespace is null)];
    }

    [Fact] void should_succeed_even_when_a_namespace_is_empty() => _result.Succeeded.ShouldBeTrue();
    [Fact] void should_still_back_up_the_empty_namespace() => _result.Taken.ShouldContain(manifest => manifest.Namespace == "empty");
    [Fact] void should_keep_both_production_backups_taken_in_the_same_second() =>
        _productionBackups.SelectMany(entry => entry.Manifest.Entries).Select(entry => entry.Type).ShouldContainOnly([BackupType.Keys, BackupType.VaultSnapshot]);

    [Fact] void should_not_read_the_planned_secrets_again() => _handler.Requests.Select(request => request.RequestUri!.AbsolutePath)
        .Where(path => string.Equals(path, "/v1/secret/data/Studio/acme/1", StringComparison.Ordinal) ||
            string.Equals(path, "/v1/secret/data/k1/Studio/acme/1", StringComparison.Ordinal))
        .ShouldContainOnly(["/v1/secret/data/Studio/acme/1", "/v1/secret/data/k1/Studio/acme/1"]);

    [Fact] void should_read_each_earlier_layout_before_its_current_layout()
    {
        var paths = _handler.Requests.Select(request => request.RequestUri!.AbsolutePath).ToList();
        paths.IndexOf("/v1/secret/data/Studio/acme/1").ShouldBeLessThan(paths.IndexOf("/v1/secret/data/k1/Studio/acme/1"));
        paths.IndexOf("/v1/secret/data/Studio/acme2/2").ShouldBeLessThan(paths.IndexOf("/v1/secret/data/k1/Other/hidden/3"));
    }

    [Fact] void should_encrypt_only_the_leftover_secrets_in_the_production_key_backup()
    {
        var backup = _productionBackups.Single(entry => entry.Manifest.Entries.Single().Type == BackupType.Keys);
        using var contents = JsonDocument.Parse(Decrypt(_storage.ContentOf(backup.RunPrefix + KeyBackupJob.KeysFile)));
        var secrets = contents.RootElement.GetProperty("secrets").EnumerateArray();
        secrets.Select(secret => (Path: secret.GetProperty("path").GetString(), Data: secret.GetProperty("data").EnumerateObject().Single().Value.GetString()))
            .ShouldContainOnly([
                ("Studio/acme2/2", "similar-namespace"),
                ("k1/Other/hidden/3", "unlisted-store"),
                ("k1/~internal/Studio/federation", "federation-secret"),
                ("~layout", "k1")]);
    }
}
#endif
