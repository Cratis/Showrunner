// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_operator_secret_has_no_connection_string : a_production_reconciliation
{
    const string ExistingClientSecret = "existing-operator-fixture";

    void Establish()
    {
        _cluster.SecretValues["apps/ledger-chronicle-operator/clientId"] = ChronicleOperatorClient.ClientId;
        _cluster.SecretValues["apps/ledger-chronicle-operator/clientSecret"] = ExistingClientSecret;
    }

    Task Because() => Reconcile();

    [Fact] void should_reapply_the_operator_secret_with_a_connection_string() =>
        (_cluster.AppliedSecretValue("ledger-chronicle-operator", ChronicleConnectionSecret.ConnectionStringKey) is { Length: > 0 }).ShouldBeTrue();

    [Fact] void should_keep_the_existing_client_secret() =>
        (_cluster.AppliedSecretValue("ledger-chronicle-operator", ChronicleCredentials.ClientSecretKey) == ExistingClientSecret).ShouldBeTrue();
}
#endif
