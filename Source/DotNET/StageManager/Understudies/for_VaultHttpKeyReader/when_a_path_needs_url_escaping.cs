// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader;

public class when_a_path_needs_url_escaping : Specification
{
    IReadOnlyList<VaultSecret> _secrets;

    async Task Because()
    {
        var handler = new StubHttpHandler();
        handler.Json["/v1/secret/metadata/St%C3%BCdio%20%23%3F%25/acme"] = """{"data":{"keys":["%2F#? é"]}}""";
        handler.Json["/v1/secret/data/St%C3%BCdio%20%23%3F%25/acme/%252F%23%3F%20%C3%A9"] = """{"data":{"data":{"key":"old-key"}}}""";
        using var reader = new VaultHttpKeyReader(new HttpClient(handler) { BaseAddress = new Uri("https://vault.example:8200") }, "test-token");
        _secrets = await reader.ReadTreeAsync("Stüdio #?%/acme", CancellationToken.None);
    }

    [Fact] void should_read_the_secret_under_its_raw_vault_path() => _secrets.Single().Path.ShouldEqual("Stüdio #?%/acme/%2F#? é");
}
#endif
