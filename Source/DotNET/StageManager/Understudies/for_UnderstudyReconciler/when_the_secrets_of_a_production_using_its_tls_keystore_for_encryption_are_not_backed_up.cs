// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

public class when_the_secrets_of_a_production_using_its_tls_keystore_for_encryption_are_not_backed_up : an_understudy_reconciliation
{
    protected override void Prepare() => _cluster.Production!.Spec.Version = "16.33.0";

    async Task Because() => await Reconcile();

    [Fact] void should_name_the_tls_secret() => Condition("ProductionSecretsIncluded").Message.ShouldContain("'ledger-chronicle-tls'");
    [Fact] void should_name_the_keystore_password() => Condition("ProductionSecretsIncluded").Message.ShouldContain("'ledger-chronicle-keystore'");
    [Fact] void should_not_name_an_encryption_secret() => Condition("ProductionSecretsIncluded").Message.ShouldNotContain("ledger-chronicle-encryption");
}
#endif
