// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyWorkload;

public class when_no_vault_ca_bundle_is_named : Specification
{
    V1PodSpec _pod;

    void Because()
    {
        var spec = UnderstudySamples.Spec();
        spec.Keys = UnderstudySamples.Keys();
        var understudy = UnderstudySamples.Understudy(spec);
        var cronJob = UnderstudyWorkload.KeysCronJob(understudy, UnderstudySamples.Production(vault: true), new("understudy:1.2.3"));
        _pod = cronJob.Spec.JobTemplate.Spec.Template.Spec;
    }

    [Fact] void should_not_add_a_vault_ca_volume() => _pod.Volumes.ShouldNotContain(volume => volume.Name == "vault-ca");
    [Fact] void should_not_mount_a_vault_ca_bundle() => _pod.Containers.Single().VolumeMounts.ShouldNotContain(mount => mount.Name == "vault-ca");
    [Fact] void should_not_configure_a_vault_ca_bundle() => _pod.Containers.Single().Env.ShouldNotContain(entry => entry.Name == "UNDERSTUDY_VAULT_CA_BUNDLE");
}
#endif
