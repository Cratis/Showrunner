// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;
using k8s.Models;

namespace Cratis.Showrunner.StageManager.Productions.for_ChronicleWorkload;

public class when_building_the_kernel_pod_of_a_federated_production : Specification
{
    const string Variable = "Cratis__Chronicle__Federation__Enrollment__Applications__0";

    V1EnvVar[] _federated;
    V1EnvVar[] _plain;

    void Because()
    {
        var federated = ProductionSamples.Production(ProductionSamples.External());
        federated.Spec.Federation.Hosted.Enabled = true;
        var plain = ProductionSamples.Production(ProductionSamples.External());

        _federated = Variables(federated);
        _plain = Variables(plain);
    }

    [Fact] void should_let_the_client_the_application_connects_as_redeem_an_enrollment_code() => _federated.Single(variable => variable.Name == Variable).ValueFrom.SecretKeyRef.Key.ShouldEqual(ChronicleCredentials.ClientIdKey);
    [Fact] void should_not_list_a_client_when_there_is_no_federation() => _plain.ShouldNotContain(variable => variable.Name == Variable);

    static V1EnvVar[] Variables(Production production) =>
        [.. ChronicleWorkload.StatefulSet(production, ChronicleKernelConfiguration.Build(production.Spec, ProductionSamples.Names)).Spec.Template.Spec.Containers[0].Env];
}
#endif
