// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultCaBundle;

public class when_reading_a_bundle : Specification
{
    [Theory]
    [InlineData("")]
    [InlineData("-----BEGIN CERTIFICATE-----\nnot a certificate\n-----END CERTIFICATE-----")]
    public void should_reject_invalid_pem(string pem) => Catch.Exception(() => VaultCaBundle.FromPem(pem)).ShouldBeOfExactType<InvalidVaultCaBundle>();

    [Fact]
    public void should_reject_an_intermediate_on_its_own()
    {
        var now = DateTimeOffset.UtcNow;
        using var root = a_vault_over_tls.CreateRoot(now);
        using var intermediate = a_vault_over_tls.CreateIntermediate(root, now);

        Catch.Exception(() => VaultCaBundle.FromPem(intermediate.ExportCertificatePem())).ShouldBeOfExactType<InvalidVaultCaBundle>();
    }

    [Fact]
    public void should_accept_comments_around_the_certificates()
    {
        using var root = a_vault_over_tls.CreateRoot(DateTimeOffset.UtcNow);
        var pem = root.ExportCertificatePem();

        Catch.Exception(() => VaultCaBundle.FromPem($"# Old root\r\n{pem}\r\n\r\n# New root\r\n{pem}\r\n# End\r\n").Dispose()).ShouldBeNull();
    }

    [Fact]
    public void should_reject_a_private_key_next_to_a_root()
    {
        using var root = a_vault_over_tls.CreateRoot(DateTimeOffset.UtcNow);
        using var key = ECDsa.Create();

        Catch.Exception(() => VaultCaBundle.FromPem($"{root.ExportCertificatePem()}\n{key.ExportPkcs8PrivateKeyPem()}")).ShouldBeOfExactType<InvalidVaultCaBundle>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_reject_a_malformed_certificate_next_to_a_root(bool malformedFirst)
    {
        using var root = a_vault_over_tls.CreateRoot(DateTimeOffset.UtcNow);
        var pem = root.ExportCertificatePem();
        const string malformed = "-----BEGIN CERTIFICATE-----\nnot a certificate\n-----END CERTIFICATE-----";

        Catch.Exception(() => VaultCaBundle.FromPem(malformedFirst ? $"{malformed}\n{pem}" : $"{pem}\n{malformed}")).ShouldBeOfExactType<InvalidVaultCaBundle>();
    }
}
#endif
