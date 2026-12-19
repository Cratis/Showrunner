// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_with_two_replicas : Specification
{
    V1PodSpec _pod;
    V1Container _container;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false, authentication: false);
        performance.Spec.Application.Replicas = 2;
        performance.Spec.Application.Strategy = ApplicationSpec.RollingUpdate;

        var desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), PerformanceSamples.Keys());
        var application = desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-app");
        _pod = application.Spec.Template.Spec;
        _container = _pod.Containers.Single();
    }

    [Fact] void should_place_each_replica_on_a_node_of_its_own() => _pod.TopologySpreadConstraints.Single().TopologyKey.ShouldEqual("kubernetes.io/hostname");
    [Fact] void should_refuse_to_share_a_node() => _pod.TopologySpreadConstraints.Single().WhenUnsatisfiable.ShouldEqual("DoNotSchedule");
    [Fact] void should_not_count_nodes_it_cannot_run_on() => _pod.TopologySpreadConstraints.Single().NodeTaintsPolicy.ShouldEqual("Honor");
    [Fact] void should_spread_each_revision_on_its_own() => _pod.TopologySpreadConstraints.Single().MatchLabelKeys.Single().ShouldEqual("pod-template-hash");
    [Fact] void should_hand_the_pod_address_over() => _container.Env.Single(variable => variable.Name == "POD_IP").ValueFrom.FieldRef.FieldPath.ShouldEqual("status.podIP");
}
#endif
