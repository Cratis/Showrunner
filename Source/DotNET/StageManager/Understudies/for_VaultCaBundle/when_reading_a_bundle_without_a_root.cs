// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultCaBundle;

public class when_reading_a_bundle_without_a_root : Specification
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
}
#endif
