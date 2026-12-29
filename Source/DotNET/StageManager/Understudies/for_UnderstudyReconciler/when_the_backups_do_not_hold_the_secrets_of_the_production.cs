// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

/// <summary>
/// The backups hold no Kubernetes Secret, with or without key backups, so the Understudy of a Production names the Secrets a restore needs without changing anything else.
/// </summary>
public class when_the_backups_do_not_hold_the_secrets_of_the_production : an_understudy_reconciliation
{
    protected override void Prepare()
    {
        _cluster.AddSecret("ledger-chronicle-federation-key", "federation.key", "federation-key-value");
        _cluster.AddSecret("ledger-chronicle-credentials", "adminPassword", "admin-password-value");
        _cluster.AddSecret("ledger-chronicle-operator", "clientSecret", "operator-secret-value");
        _cluster.AddSecret("ledger-chronicle-encryption", "active.password", "encryption-password-value");
    }

    async Task Because() => await Reconcile();

    [Fact] void should_say_they_are_not_included() => Condition("ProductionSecretsIncluded").Status.ShouldEqual("False");
    [Fact] void should_give_the_reason() => Condition("ProductionSecretsIncluded").Reason.ShouldEqual("NotIncluded");
    [Fact] void should_name_the_federation_key() => Condition("ProductionSecretsIncluded").Message.ShouldContain("'ledger-chronicle-federation-key'");
    [Fact] void should_name_the_credentials() => Condition("ProductionSecretsIncluded").Message.ShouldContain("'ledger-chronicle-credentials'");
    [Fact] void should_name_the_operator_client() => Condition("ProductionSecretsIncluded").Message.ShouldContain("'ledger-chronicle-operator'");
    [Fact] void should_name_the_encryption_secret() => Condition("ProductionSecretsIncluded").Message.ShouldContain("'ledger-chronicle-encryption'");
    [Fact] void should_not_name_the_tls_secret() => Condition("ProductionSecretsIncluded").Message.ShouldNotContain("ledger-chronicle-tls");
    [Fact] void should_not_name_the_keystore_password() => Condition("ProductionSecretsIncluded").Message.ShouldNotContain("ledger-chronicle-keystore");
    [Fact] void should_stay_scheduled() => _phase.ShouldEqual(UnderstudyPhase.Scheduled);
    [Fact] void should_leave_the_health_of_the_backups_alone() => Condition(UnderstudyConditions.BackupsHealthy).Reason.ShouldEqual("NoBackupYet");
    [Fact] void should_publish_nothing() => _sink.Facts.ShouldBeEmpty();
    [Fact] void should_not_hold_the_federation_key() => StatusAsJson.ShouldNotContain("federation-key-value");
    [Fact] void should_not_hold_the_administrator_password() => StatusAsJson.ShouldNotContain("admin-password-value");
    [Fact] void should_not_hold_the_operator_secret() => StatusAsJson.ShouldNotContain("operator-secret-value");
    [Fact] void should_not_hold_the_encryption_password() => StatusAsJson.ShouldNotContain("encryption-password-value");
}
#endif
