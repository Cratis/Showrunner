// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_operator_secret_is_deleted : a_production_reconciliation
{
    const string RegisteredCredential = "registered-operator-fixture";
    const string OperatorSecret = "ledger-chronicle-operator";

    (string Status, string Reason) _beforeDeletion;
    (string Status, string Reason) _afterDeletion;

    void Establish()
    {
        _cluster.StatefulSetsReady = true;
        _cluster.SecretValues[$"apps/{OperatorSecret}/clientSecret"] = RegisteredCredential;
        _authentication.AuthenticatesAsync(ProductionSamples.Names, Arg.Any<string>(), CertificateAuthority, Arg.Any<CancellationToken>())
            .Returns(call => string.Equals((string)call[1], RegisteredCredential, StringComparison.Ordinal));
    }

    async Task Because()
    {
        await Reconcile();
        _beforeDeletion = Readiness();

        _cluster.SecretValues.Remove($"apps/{OperatorSecret}/clientSecret");
        _cluster.Applied.Remove(_cluster.AppliedNamed<V1Secret>(OperatorSecret)!);
        await Reconcile();
        _afterDeletion = Readiness();

        await _cluster.ApplyAsync(ChronicleOperatorClient.Create(_production, RegisteredCredential), CancellationToken.None);
        await Reconcile();
    }

    [Fact] void should_report_ready_with_the_registered_credential() => _beforeDeletion.ShouldEqual(("True", "Registered"));
    [Fact] void should_not_report_the_replacement_ready_even_with_all_replicas_ready() => _afterDeletion.ShouldEqual(("False", "AuthenticationUnverified"));
    [Fact] void should_report_ready_again_when_the_registered_credential_is_restored() => Readiness().ShouldEqual(("True", "Registered"));
    [Fact] void should_keep_chronicle_ready_for_applications() => Condition(ProductionConditions.ChronicleReady).Status.ShouldEqual("True");

    (string Status, string Reason) Readiness()
    {
        var condition = Condition(ProductionConditions.OperatorClientReady);
        return (condition.Status, condition.Reason);
    }
}
#endif
