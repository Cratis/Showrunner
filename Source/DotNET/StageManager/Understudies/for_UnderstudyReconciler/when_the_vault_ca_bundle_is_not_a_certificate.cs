// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

public class when_the_vault_ca_bundle_is_not_a_certificate : an_understudy_reconciliation
{
    protected override bool Vault => true;

    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.Keys = UnderstudySamples.Keys();
        spec.Keys.VaultCaBundle = new() { ConfigMapName = "vault-ca", Key = "trust.pem" };
        return spec;
    }

    void Establish() => _cluster.ConfigMapValues["apps/vault-ca/trust.pem"] = "not a certificate";

    async Task Because() => await Reconcile();

    [Fact] void should_not_schedule_the_key_backups() => KeysCronJob.ShouldBeNull();
    [Fact] void should_record_the_bundle_as_invalid() => Condition(UnderstudyConditions.KeyBackupsReady).Reason.ShouldEqual("VaultCaBundleInvalid");
}
#endif
