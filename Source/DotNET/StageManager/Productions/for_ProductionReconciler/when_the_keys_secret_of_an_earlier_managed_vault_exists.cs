// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_keys_secret_of_an_earlier_managed_vault_exists : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Vault.Mode = ProductionModes.Managed;
        spec.Vault.Managed.Tier = ProductionManagedVault.ProductionTier;
        return spec;
    }

    void Establish()
    {
        _cluster.ExistingSecrets.Add("apps/ledger-vault-keys");
        for (var node = 0; node < 3; node++)
        {
            _cluster.VaultNodesInitialized[FakeProductionCluster.VaultNode(node)] = false;
        }
    }

    Task Because() => Reconcile();

    [Fact] void should_say_secrets_of_an_earlier_vault_are_in_the_way() => Condition(ProductionConditions.VaultReady).Reason.ShouldEqual("SecretsFromEarlierVault");
    [Fact] void should_name_the_secret() => Condition(ProductionConditions.VaultReady).Message.ShouldContain("'ledger-vault-keys'");
    [Fact] void should_not_apply_chronicle() => Chronicle.ShouldBeNull();
}
#endif
