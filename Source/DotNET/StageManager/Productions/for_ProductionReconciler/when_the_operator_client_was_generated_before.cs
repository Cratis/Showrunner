// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_operator_client_was_generated_before : a_production_reconciliation
{
    void Establish()
    {
        _cluster.SecretValues["apps/ledger-chronicle-credentials/clientId"] = "showrunner-applications";
        _cluster.SecretValues["apps/ledger-chronicle-credentials/clientSecret"] = "kept-client-secret";
        _cluster.SecretValues["apps/ledger-chronicle-credentials/adminPassword"] = "kept-admin-password";
        _cluster.SecretValues["apps/ledger-chronicle-operator/clientId"] = "showrunner-operator";
        _cluster.SecretValues["apps/ledger-chronicle-operator/clientSecret"] = "kept-operator-secret";
        _cluster.SecretValues["apps/ledger-chronicle-operator/connectionString"] = "chronicle+srv://showrunner-operator:kept-operator-secret@ledger-chronicle.apps.svc.cluster.local?skipTlsValidation=false";
    }

    Task Because() => Reconcile();

    [Fact] void should_not_reapply_the_operator_secret() => _cluster.AppliedNamed<V1Secret>("ledger-chronicle-operator").ShouldBeNull();
    [Fact] void should_bootstrap_the_operator_client_from_the_kept_secret() => Environment("Cratis__Chronicle__Clients__1__ClientSecret")!.ValueFrom.SecretKeyRef.Name.ShouldEqual("ledger-chronicle-operator");

    [Fact]
    void should_wait_for_chronicle_before_reporting_the_operator_client_ready()
    {
        var condition = Condition(ProductionConditions.OperatorClientReady);
        (condition.Status, condition.Reason).ShouldEqual(("False", "WaitingForChronicle"));
    }
}
#endif
