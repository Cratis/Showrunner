// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_that_calls_the_kubernetes_api : Specification
{
    DesiredPerformance _desired;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: true, authentication: true);
        performance.Spec.Application.KubernetesAccess = true;
        _desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), PerformanceSamples.Keys());
    }

    [Fact] void should_give_the_application_the_token_of_its_service_account() => _desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-app").Spec.Template.Spec.AutomountServiceAccountToken.ShouldEqual(true);
    [Fact] void should_give_no_other_component_a_token() => _desired.Deployments.Where(deployment => deployment.Metadata.Name != "crm-app").All(deployment => deployment.Spec.Template.Spec.AutomountServiceAccountToken == false).ShouldBeTrue();
}
#endif
