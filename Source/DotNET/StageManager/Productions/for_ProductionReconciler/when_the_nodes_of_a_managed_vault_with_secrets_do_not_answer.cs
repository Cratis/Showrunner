// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_nodes_of_a_managed_vault_with_secrets_do_not_answer : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Vault.Mode = ProductionModes.Managed;
        return spec;
    }

    void Establish() => _cluster.ExistingSecrets.Add("apps/ledger-vault-keys");

    Task Because() => Reconcile();

    [Fact] void should_say_the_vault_is_not_ready() => Condition(ProductionConditions.VaultReady).Reason.ShouldEqual("NotReady");
}
#endif
