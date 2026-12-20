// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

public class when_the_production_caps_the_maximum_age : an_understudy_reconciliation
{
    UnderstudyJobConfiguration Configuration => UnderstudyJobConfiguration.FromJson(
        BackupCronJob!.Spec.JobTemplate.Spec.Template.Spec.Containers.Single().Env
            .Single(variable => variable.Name == UnderstudyJobEnvironment.Configuration).Value);

    protected override void Prepare() => _cluster.Production!.Spec.BackupMaxAgeDays = 14;

    async Task Because() => await Reconcile();

    [Fact] void should_set_the_bucket_expiry_to_14_days() => Data.ExpiryDays.ShouldEqual(14);
    [Fact] void should_say_the_lifecycle_is_enforced() => Condition(UnderstudyConditions.LifecycleEnforced).Status.ShouldEqual("True");
    [Fact] void should_set_the_job_pruning_age_to_14_days() => Configuration.Retention.MaxAgeDays.ShouldEqual(14);
}
#endif
