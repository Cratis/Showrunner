// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_listing_the_mount_is_refused : a_vault_with_keys
{
    const string RefusalDetail = "private-path-or-value";

    StubHttpHandler _handler;

    void Establish()
    {
        _handler = new();
        _handler.Json["/v1/secret/metadata/"] = $$"""{"errors":["{{RefusalDetail}}"]}""";
        _handler.Status["/v1/secret/metadata/"] = HttpStatusCode.Forbidden;
        _handler.Json["/v1/secret/metadata/Studio/acme"] = """{"data":{"keys":["1"]}}""";
        _handler.Json["/v1/secret/data/Studio/acme/1"] = """{"data":{"data":{"key":"planned-key"}}}""";
        _handler.Reasons["/v1/secret/metadata/"] = RefusalDetail;
    }

    async Task Because()
    {
        using var reader = new VaultHttpKeyReader(new HttpClient(_handler) { BaseAddress = new Uri("https://vault.example:8200") }, "test-token");
        _result = await Job(new FakeChronicleDirectory(new([new("Studio", ["acme"])])), reader).RunAsync(_configuration, CancellationToken.None);
    }

    [Fact] void should_fail_the_run() => _result.Succeeded.ShouldBeFalse();
    [Fact] void should_keep_the_namespace_backup() => DecryptedKeys("Studio", "acme").ShouldContain("planned-key");
    [Fact] void should_report_only_the_type_of_the_listing_failure() => _result.Failed.Single().Reason.ShouldContain(nameof(HttpRequestException));
    [Fact] void should_not_disclose_vault_details() => _result.Failed.Single().Reason.Contains(RefusalDetail, StringComparison.Ordinal).ShouldBeFalse();
}
#endif
