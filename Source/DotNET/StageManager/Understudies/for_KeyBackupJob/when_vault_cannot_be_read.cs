// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using System.Text;
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_vault_cannot_be_read : a_vault_with_keys
{
    const string GlobexListing = "/v1/secret/metadata/Studio/globex";
    const string GlobexSecret = "/v1/secret/data/Studio/globex/private-secret-name";

    [Theory]
    [InlineData(GlobexListing, HttpStatusCode.Unauthorized, true)]
    [InlineData(GlobexSecret, HttpStatusCode.Forbidden, true)]
    [InlineData(GlobexListing, HttpStatusCode.InternalServerError, false)]
    public async Task should_report_the_failure_safely_without_removing_older_backups(string path, HttpStatusCode status, bool accessDenied)
    {
        var expired = SeedExpiredBackups();
        var handler = new StubHttpHandler();
        handler.Json["/v1/secret/metadata/Studio/acme"] = """{"data":{"keys":["1"]}}""";
        handler.Json["/v1/secret/data/Studio/acme/1"] = JsonSerializer.Serialize(new { data = new { data = new { key = AcmeKey } } });
        handler.Json[GlobexListing] = """{"data":{"keys":["private-secret-name"]}}""";
        handler.Json[path] = $$"""{"errors":["{{GlobexKey}}"]}""";
        handler.Status[path] = status;
        handler.Reasons[path] = "private-vault-reason";
        using var reader = new VaultHttpKeyReader(new HttpClient(handler) { BaseAddress = new Uri("https://vault.example:8200") }, "test-token");

        var result = await Job(vault: reader).RunAsync(_configuration, CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        result.Refused.ShouldBeFalse();
        result.Taken.Select(manifest => manifest.Namespace).ShouldContainOnly(["acme"]);
        _storage.Keys.Any(key => key.Contains("/globex/", StringComparison.Ordinal)).ShouldBeFalse();
        _storage.Keys.Any(key => Encoding.UTF8.GetString(_storage.ContentOf(key)).Contains(AcmeKey, StringComparison.Ordinal)).ShouldBeFalse();
        expired.All(_storage.Has).ShouldBeTrue();
        var failure = result.Failed.Single();
        failure.VaultAccessDenied.ShouldEqual(accessDenied);
        var reason = failure.Reason;
        reason.ShouldNotContain(GlobexKey);
        reason.ShouldNotContain("private-vault-reason");
        reason.ShouldNotContain("private-secret-name");
        if (accessDenied)
        {
            reason.ShouldContain("valid and has not expired");
            reason.ShouldContain("list on secret/metadata/ and secret/metadata/*");
            reason.ShouldContain("read on secret/data/*");
            reason.ShouldContain("keys-and-erasure.md");
            var logged = ErrorLogs();
            logged.ShouldContain(reason);
            logged.ShouldNotContain(GlobexKey);
            logged.ShouldNotContain("private-vault-reason");
            logged.ShouldNotContain("private-secret-name");
        }
        else
        {
            reason.ShouldContain(nameof(HttpRequestException));
            reason.ShouldNotContain("secret/metadata/");
        }
    }
}
#endif
