// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_a_vault_read_times_out : a_vault_with_keys
{
    string[] _expired;
    VaultWithTimedOutListing _handler;

    void Establish()
    {
        _expired = SeedExpiredBackups();
        _handler = new();
        _handler.Json["/v1/secret/metadata/Studio/globex"] = """{"data":{"keys":["1"]}}""";
        _handler.Json["/v1/secret/data/Studio/globex/1"] = JsonSerializer.Serialize(new { data = new { data = new { key = GlobexKey } } });
    }

    async Task Because()
    {
        using var reader = new VaultHttpKeyReader(new HttpClient(_handler) { BaseAddress = new Uri("https://vault.example:8200") }, "test-token");
        _result = await Job(vault: reader).RunAsync(_configuration, CancellationToken.None);
    }

    [Fact] void should_fail_the_run() => _result.Succeeded.ShouldBeFalse();
    [Fact] void should_back_up_the_next_namespace() => DecryptedKeys("Studio", "globex").ShouldContain(GlobexKey);
    [Fact] void should_keep_the_expired_backups_and_orphan() => _expired.All(_storage.Has).ShouldBeTrue();

    sealed class VaultWithTimedOutListing : StubHttpHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            request.RequestUri!.AbsolutePath == "/v1/secret/metadata/Studio/acme"
                ? Task.FromException<HttpResponseMessage>(new TaskCanceledException("The Vault request timed out.", new TimeoutException()))
                : base.SendAsync(request, cancellationToken);
    }
}
#endif
