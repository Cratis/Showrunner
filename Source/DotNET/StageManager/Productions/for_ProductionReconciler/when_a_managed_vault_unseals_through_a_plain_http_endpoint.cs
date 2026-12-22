// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_a_managed_vault_unseals_through_a_plain_http_endpoint : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Vault.Mode = ProductionModes.Managed;
        spec.Vault.Managed.Unseal = new()
        {
            Mode = ProductionVaultUnseal.CloudKeyService,
            Cloud = new()
            {
                Provider = VaultCloudProviders.Aws,
                Settings = new Dictionary<string, string> { ["region"] = "eu-west-1", ["kmsKeyId"] = "key", ["endpoint"] = "http://kms.internal:4566" }
            }
        };
        return spec;
    }

    void Establish()
    {
        _cluster.StatefulSetsReady = true;
        _cluster.SecretValues["apps/ledger-vault-chronicle/token"] = "chronicle-token";
        _cluster.SecretValues["apps/transit-token/token"] = "transit-token";
    }

    Task Because() => Reconcile();

    [Fact] void should_warn_about_plain_http() => Condition(ProductionConditions.VaultUnsealOverTls).Status.ShouldEqual("False");
    [Fact] void should_give_the_reason() => Condition(ProductionConditions.VaultUnsealOverTls).Reason.ShouldEqual("PlainHttp");
    [Fact] void should_name_the_field() => Condition(ProductionConditions.VaultUnsealOverTls).Message.ShouldContain("vault.managed.unseal.cloud.settings.endpoint");
    [Fact] void should_not_repeat_the_address() => StatusAsJson.Contains("kms.internal", StringComparison.Ordinal).ShouldBeFalse();
    [Fact] void should_still_be_ready() => _phase.ShouldEqual(ProductionPhase.Ready);
}
#endif
