// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyWorkload;

public class when_a_job_exits_with_vault_access_denied : Specification
{
    V1JobSpec _keys;
    V1JobSpec _snapshot;
    V1JobSpec _data;
    V1JobSpec _legacy;

    void Because()
    {
        var spec = UnderstudySamples.Spec();
        spec.LegacyImport = new();
        spec.Keys = UnderstudySamples.Keys();
        var understudy = UnderstudySamples.Understudy(spec);
        var production = UnderstudySamples.Production(vault: true);
        var options = new UnderstudyOptions("understudy:1.2.3");

        _keys = UnderstudyWorkload.KeysCronJob(understudy, production, options).Spec.JobTemplate.Spec;
        _snapshot = UnderstudyWorkload.VaultSnapshotJob(understudy, production, options, "first").Spec;
        _data = UnderstudyWorkload.BackupCronJob(understudy, production, options).Spec.JobTemplate.Spec;
        _legacy = UnderstudyWorkload.LegacyImportJob(understudy, production, options).Spec;
    }

    [Fact]
    void should_classify_exit_code_three_of_the_keys_container_as_a_job_failure()
    {
        var rule = _keys.PodFailurePolicy.Rules.Single();
        rule.Action.ShouldEqual("FailJob");
        rule.OnExitCodes.OperatorProperty.ShouldEqual("In");
        rule.OnExitCodes.Values.ShouldContainOnly([3]);
        rule.OnExitCodes.ContainerName.ShouldEqual(_keys.Template.Spec.Containers.Single().Name);
    }

    [Fact] void should_not_classify_failures_of_other_jobs_as_key_access_denied() =>
        new[] { _snapshot, _data, _legacy }.All(spec => spec.PodFailurePolicy is null).ShouldBeTrue();
}
#endif
