// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader;

public class when_the_vault_certificate_cannot_be_verified : Specification
{
    [Theory]
    [InlineData("127.0.0.1", true, "unrelated", null)]
    [InlineData("unrelated.example", true, "matching", "RemoteCertificateNameMismatch")]
    [InlineData("127.0.0.1", false, "matching", "NotValidForUsage")]
    [InlineData("127.0.0.1", true, "none", null)]
    public async Task should_reject_the_connection_before_sending_a_request(string hostname, bool serverAuthentication, string trust, string? reason)
    {
        using var vault = new a_vault_over_tls(hostname, serverAuthentication);
        using var unrelated = a_vault_over_tls.CreateRoot(DateTimeOffset.UtcNow);
        using var bundle = trust switch
        {
            "matching" => VaultCaBundle.FromPem(vault.RootPem),
            "unrelated" => VaultCaBundle.FromPem(unrelated.ExportCertificatePem()),
            _ => null,
        };
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var served = vault.ServeAsync(deadline.Token);
        using var reader = VaultHttpKeyReader.Connect(vault.Address, "test-token", bundle);

        var failure = await Catch.Exception(async () => await reader.TakeSnapshotAsync(deadline.Token));

        (await served).ShouldEqual(0);
        failure.ShouldBeOfExactType<VaultNotTrusted>();
        failure.InnerException.ShouldBeOfExactType<HttpRequestException>();
        if (reason is not null)
        {
            failure.Message.ShouldContain(reason);
        }
    }
}
#endif
