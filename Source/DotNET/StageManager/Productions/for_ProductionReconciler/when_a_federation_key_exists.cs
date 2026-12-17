// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_a_federation_key_exists : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.Managed();
        spec.Graph = new() { Mode = ProductionModes.Managed };
        return spec;
    }

    void Establish()
    {
        _cluster.MongoDBState = ManagedMongoDB.ReadyState;
        _cluster.SecretValues[$"apps/ledger-mongodb-users/{ManagedMongoDB.UserKey}"] = "fake-database-admin";
        _cluster.SecretValues[$"apps/ledger-mongodb-users/{ManagedMongoDB.PasswordKey}"] = "fake-database-password";
        _cluster.SecretValues[$"apps/ledger-chronicle-federation-key/{ChronicleWorkload.FederationKeyKey}"] = "fake-key";
    }

    Task Because() => Reconcile();

    // A new key would make the identity the kernel holds unreadable.
    [Fact] void should_not_replace_it() => _cluster.Applied.ShouldNotContain(resource => resource.Metadata.Name == "ledger-chronicle-federation-key");
}
#endif
