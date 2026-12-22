// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyValidator;

public class when_the_vault_ca_bundle_does_not_name_one_source : Specification
{
    [Theory]
    [InlineData("vault-ca-secret", "vault-ca-configmap", "VaultCaBundleAmbiguous")]
    [InlineData("", "", "VaultCaBundleMissing")]
    public void should_refuse_the_spec(string secretName, string configMapName, string reason)
    {
        var spec = UnderstudySamples.Spec();
        spec.Keys = UnderstudySamples.Keys();
        spec.Keys.VaultCaBundle = new() { SecretName = secretName, ConfigMapName = configMapName };

        UnderstudyValidator.Validate(spec).Single().Reason.ShouldEqual(reason);
    }
}
#endif
