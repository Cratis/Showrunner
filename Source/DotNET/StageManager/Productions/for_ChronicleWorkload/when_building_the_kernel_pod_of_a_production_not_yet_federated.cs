// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;
using k8s.Models;

namespace Cratis.Showrunner.StageManager.Productions.for_ChronicleWorkload;

public class when_building_the_kernel_pod_of_a_production_not_yet_federated : Specification
{
    const string Variable = "Cratis__Chronicle__Federation__Enrollment__Applications__0";

    V1EnvVar[] _plain;
    V1EnvVar[] _federated;

    void Because()
    {
        // The connection page of the application is how a production becomes federated, so the kernel must already let the application redeem a code.
        var plain = ProductionSamples.Production(ProductionSamples.External());
        var federated = ProductionSamples.Production(ProductionSamples.External());
        federated.Spec.Federation.Hosted.Enabled = true;

        _plain = Variables(plain);
        _federated = Variables(federated);
    }

    [Fact] void should_let_the_client_the_application_connects_as_redeem_an_enrollment_code() => _plain.Single(variable => variable.Name == Variable).ValueFrom.SecretKeyRef.Key.ShouldEqual(ChronicleCredentials.ClientIdKey);
    [Fact] void should_list_it_once_when_federation_is_on() => _federated.Count(variable => variable.Name == Variable).ShouldEqual(1);

    static V1EnvVar[] Variables(Production production) =>
        [.. ChronicleWorkload.StatefulSet(production, ChronicleKernelConfiguration.Build(production.Spec, ProductionSamples.Names), 0).Spec.Template.Spec.Containers[0].Env];
}
#endif
