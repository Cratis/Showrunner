// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Connections;
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_operator_connection_secret_needs_updating : a_production_reconciliation
{
    const string ExistingClientSecret = "existing-operator-fixture";

    [Theory]
    [InlineData(null)]
    [InlineData("chronicle+srv://showrunner-operator:existing-operator-fixture@ledger-chronicle.apps.svc.cluster.local")]
    async Task should_require_validation_without_changing_the_secret(string? previousConnection)
    {
        _cluster.SecretValues["apps/ledger-chronicle-operator/clientId"] = ChronicleOperatorClient.ClientId;
        _cluster.SecretValues["apps/ledger-chronicle-operator/clientSecret"] = ExistingClientSecret;
        if (previousConnection is not null)
        {
            _cluster.SecretValues["apps/ledger-chronicle-operator/connectionString"] = previousConnection;
        }

        await Reconcile();

        var connection = new ChronicleConnectionString(_cluster.AppliedSecretValue("ledger-chronicle-operator", ChronicleConnectionSecret.ConnectionStringKey)!);
        connection.SkipTlsValidation.ShouldBeFalse();
        (_cluster.AppliedSecretValue("ledger-chronicle-operator", ChronicleCredentials.ClientSecretKey) == ExistingClientSecret).ShouldBeTrue();
    }
}
#endif
