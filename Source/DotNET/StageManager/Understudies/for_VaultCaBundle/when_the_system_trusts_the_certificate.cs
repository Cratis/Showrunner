// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net.Security;
using Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader.given;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultCaBundle;

public class when_the_system_trusts_the_certificate : Specification
{
    [Fact]
    public void should_accept_the_system_verdict_without_using_the_bundle()
    {
        using var unrelatedRoot = a_vault_over_tls.CreateRoot(DateTimeOffset.UtcNow);
        using var bundle = VaultCaBundle.FromPem(unrelatedRoot.ExportCertificatePem());

        bundle.Trusts(null, null, SslPolicyErrors.None).ShouldBeTrue();
    }
}
#endif
