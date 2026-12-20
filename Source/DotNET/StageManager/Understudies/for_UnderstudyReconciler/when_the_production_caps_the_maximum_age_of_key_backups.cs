// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

public class when_the_production_caps_the_maximum_age_of_key_backups : an_understudy_reconciliation
{
    UnderstudyJobConfiguration Configuration => UnderstudyJobConfiguration.FromJson(
        KeysCronJob!.Spec.JobTemplate.Spec.Template.Spec.Containers.Single().Env
            .Single(variable => variable.Name == UnderstudyJobEnvironment.Configuration).Value);

    protected override bool Vault => true;

    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.Keys = UnderstudySamples.Keys();
        return spec;
    }

    protected override void Prepare() => _cluster.Production!.Spec.BackupMaxAgeDays = 14;

    async Task Because() => await Reconcile();

    [Fact] void should_set_the_bucket_expiry_to_14_days() => Keys.ExpiryDays.ShouldEqual(14);
    [Fact] void should_say_the_key_backups_are_ready() => Condition(UnderstudyConditions.KeyBackupsReady).Status.ShouldEqual("True");
    [Fact] void should_set_the_job_pruning_age_to_14_days() => Configuration.KeysMaxAgeDays.ShouldEqual(14);
}
#endif
