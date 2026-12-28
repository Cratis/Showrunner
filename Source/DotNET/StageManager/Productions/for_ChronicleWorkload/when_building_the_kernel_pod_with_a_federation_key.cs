// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;
using k8s.Models;

namespace Cratis.Showrunner.StageManager.Productions.for_ChronicleWorkload;

public class when_building_the_kernel_pod_with_a_federation_key : Specification
{
    V1StatefulSet _statefulSet;

    void Because()
    {
        var production = ProductionSamples.Production(ProductionSamples.External());
        _statefulSet = ChronicleWorkload.StatefulSet(production, ChronicleKernelConfiguration.Build(production.Spec, ProductionSamples.Names), 0);
    }

    [Fact] void should_tell_the_kernel_where_the_key_is() => _statefulSet.Spec.Template.Spec.Containers[0].Env.Single(variable => variable.Name == "Cratis__Chronicle__Federation__Hosted__KeyEncryptionKeyPath").Value.ShouldEqual("/run/secrets/chronicle-federation-key/key");
    [Fact] void should_mount_the_key_from_its_secret() => _statefulSet.Spec.Template.Spec.Volumes.Single(volume => volume.Name == "chronicle-federation-key").Secret.SecretName.ShouldEqual(ProductionSamples.Names.FederationKey);
    [Fact] void should_mount_it_read_only() => _statefulSet.Spec.Template.Spec.Containers[0].VolumeMounts.Single(mount => mount.Name == "chronicle-federation-key").ReadOnlyProperty.ShouldEqual(true);
}
#endif
