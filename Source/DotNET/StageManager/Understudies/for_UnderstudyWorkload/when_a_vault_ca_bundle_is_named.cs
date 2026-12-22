// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyWorkload;

public class when_a_vault_ca_bundle_is_named : Specification
{
    [Theory]
    [InlineData(true, null, "ca.crt")]
    [InlineData(false, "trust.pem", "trust.pem")]
    public void should_mount_the_selected_ca_bundle_only_in_vault_jobs(bool fromSecret, string? key, string expectedKey)
    {
        var spec = UnderstudySamples.Spec();
        spec.LegacyImport = new();
        spec.Keys = UnderstudySamples.Keys();
        spec.Keys.VaultCaBundle = fromSecret
            ? new() { SecretName = "private-vault-ca", Key = key }
            : new() { ConfigMapName = "private-vault-ca", Key = key };
        var understudy = UnderstudySamples.Understudy(spec);
        var production = UnderstudySamples.Production(vault: true);
        var options = new UnderstudyOptions("understudy:1.2.3");

        var keys = UnderstudyWorkload.KeysCronJob(understudy, production, options).Spec.JobTemplate.Spec.Template.Spec;
        var snapshot = UnderstudyWorkload.VaultSnapshotJob(understudy, production, options, "first").Spec.Template.Spec;
        var backup = UnderstudyWorkload.BackupCronJob(understudy, production, options).Spec.JobTemplate.Spec.Template.Spec;
        var legacy = UnderstudyWorkload.LegacyImportJob(understudy, production, options).Spec.Template.Spec;

        foreach (var pod in new[] { keys, snapshot })
        {
            var volume = pod.Volumes.Single(volume => volume.Name == "vault-ca");
            (volume.Secret?.SecretName, volume.ConfigMap?.Name).ShouldEqual(fromSecret ? ("private-vault-ca", null) : (null, "private-vault-ca"));
            var item = (volume.Secret?.Items ?? volume.ConfigMap.Items).Single();
            (item.Key, item.Path).ShouldEqual((expectedKey, "ca.crt"));
            var container = pod.Containers.Single();
            var mount = container.VolumeMounts.Single(mount => mount.Name == "vault-ca");
            (mount.MountPath, mount.ReadOnlyProperty).ShouldEqual(("/vault-ca", true));
            container.Env.Single(entry => entry.Name == "UNDERSTUDY_VAULT_CA_BUNDLE").Value.ShouldEqual("/vault-ca/ca.crt");
        }

        foreach (var pod in new[] { backup, legacy })
        {
            pod.Volumes.ShouldNotContain(volume => volume.Name == "vault-ca");
            pod.Containers.Single().VolumeMounts.ShouldNotContain(mount => mount.Name == "vault-ca");
            pod.Containers.Single().Env.ShouldNotContain(entry => entry.Name == "UNDERSTUDY_VAULT_CA_BUNDLE");
        }
    }
}
#endif
