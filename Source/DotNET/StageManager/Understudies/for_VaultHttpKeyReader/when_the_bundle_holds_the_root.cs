// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader;

public class when_the_bundle_holds_the_root : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_read_the_keys_with_the_intermediate_from_the_server_or_the_bundle(bool server_sends_intermediate)
    {
        using var vault = new a_vault_over_tls(sendIntermediate: server_sends_intermediate);
        using var unrelated = a_vault_over_tls.CreateRoot(DateTimeOffset.UtcNow);
        var pem = $"{unrelated.ExportCertificatePem()}\n{vault.RootPem}";
        if (!server_sends_intermediate)
        {
            pem += $"\n{vault.IntermediatePem}";
        }

        using var bundle = VaultCaBundle.FromPem(pem);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var served = vault.ServeAsync(deadline.Token);
        IReadOnlyList<VaultSecret> keys;
        using (var reader = VaultHttpKeyReader.Connect(vault.Address, "test-token", bundle))
        {
            keys = await reader.ReadTreeAsync("Studio/acme", deadline.Token);
        }

        keys.Single().Data["key"].ShouldEqual("one");
        (await served).ShouldEqual(2);
    }
}
#endif
