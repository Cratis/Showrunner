// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Connections;
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_chronicle_is_ready_with_the_operator_client : a_production_reconciliation
{
    const string OperatorSecret = "ledger-chronicle-operator";

    void Establish() => _cluster.StatefulSetsReady = true;

    Task Because() => Reconcile();

    [Theory]
    [InlineData("Cratis__Chronicle__Clients__1__ClientId", "clientId")]
    [InlineData("Cratis__Chronicle__Clients__1__ClientSecret", "clientSecret")]
    void should_bootstrap_the_operator_client_from_its_own_secret(string variable, string key)
    {
        var reference = Environment(variable)!.ValueFrom.SecretKeyRef;
        (reference.Name, reference.Key).ShouldEqual((OperatorSecret, key));
    }

    [Fact] void should_name_the_client_showrunner_operator() => _cluster.AppliedSecretValue(OperatorSecret, "clientId").ShouldEqual("showrunner-operator");
    [Fact] void should_use_a_different_secret_than_applications() => (_cluster.AppliedSecretValue(OperatorSecret, "clientSecret") != _cluster.AppliedSecretValue("ledger-chronicle-credentials", "clientSecret")).ShouldBeTrue();
    [Fact] void should_connect_as_the_operator_client() => _cluster.AppliedSecretValue(OperatorSecret, "connectionString")!.StartsWith("chronicle+srv://showrunner-operator:", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_require_certificate_validation() => new ChronicleConnectionString(_cluster.AppliedSecretValue(OperatorSecret, "connectionString")!).SkipTlsValidation.ShouldBeFalse();
    [Fact] void should_not_grant_enrollment_to_the_operator_client() => Environment("Cratis__Chronicle__Federation__Enrollment__Applications__1").ShouldBeNull();
    [Fact] void should_report_the_operator_client_ready() => Condition(ProductionConditions.OperatorClientReady).Status.ShouldEqual("True");
    [Fact] void should_keep_the_client_secret_out_of_the_status() => StatusAsJson.Contains(_cluster.AppliedSecretValue(OperatorSecret, "clientSecret")!, StringComparison.Ordinal).ShouldBeFalse();
}
#endif
