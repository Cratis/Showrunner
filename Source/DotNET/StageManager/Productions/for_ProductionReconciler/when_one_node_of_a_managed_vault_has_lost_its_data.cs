// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_one_node_of_a_managed_vault_has_lost_its_data : a_production_reconciliation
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
        _cluster.VaultNodesInitialized[FakeProductionCluster.VaultNode(0)] = false;
        _cluster.VaultNodesInitialized[FakeProductionCluster.VaultNode(1)] = true;
        _cluster.VaultNodesInitialized[FakeProductionCluster.VaultNode(2)] = true;
    }

    Task Because() => Reconcile();

    [Fact] void should_say_the_vault_is_not_ready() => Condition(ProductionConditions.VaultReady).Reason.ShouldEqual("NotReady");
}
#endif
