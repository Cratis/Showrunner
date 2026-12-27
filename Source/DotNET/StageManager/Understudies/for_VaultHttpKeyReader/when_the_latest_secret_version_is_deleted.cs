// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader;

public class when_the_latest_secret_version_is_deleted : Specification
{
    IReadOnlyList<VaultSecret> _secrets;

    async Task Because()
    {
        var handler = new StubHttpHandler();
        handler.Json["/v1/secret/metadata/Studio/acme"] = """{"data":{"keys":["deleted","live"]}}""";
        handler.Json["/v1/secret/data/Studio/acme/live"] = """{"data":{"data":{"key":"live-key"}}}""";
        using var reader = new VaultHttpKeyReader(new HttpClient(handler) { BaseAddress = new Uri("https://vault.example:8200") }, "test-token");
        _secrets = await reader.ReadTreeAsync("Studio/acme", CancellationToken.None);
    }

    [Fact] void should_return_only_the_live_secret() => _secrets.Select(secret => secret.Path).ShouldContainOnly(["Studio/acme/live"]);
}
#endif
