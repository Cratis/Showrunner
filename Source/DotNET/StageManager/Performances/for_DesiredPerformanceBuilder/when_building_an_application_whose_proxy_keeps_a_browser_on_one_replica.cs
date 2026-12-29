// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_whose_proxy_keeps_a_browser_on_one_replica : Specification
{
    V1Service _replicas;
    V1Service _application;
    DesiredPerformance _unpinned;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.Application.Replicas = 2;
        performance.Spec.AuthProxy.StickyRouting = true;

        var desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), PerformanceSamples.Keys());
        _replicas = desired.Services.Single(service => service.Metadata.Name == "crm-app-replicas");
        _application = desired.Services.Single(service => service.Metadata.Name == "crm-app");
        _unpinned = DesiredPerformanceBuilder.Build(PerformanceSamples.Performance(onboarding: false), new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), PerformanceSamples.Keys());
    }

    [Fact] void should_name_each_pod_on_its_own() => _replicas.Spec.ClusterIP.ShouldEqual("None");
    [Fact] void should_name_only_ready_pods() => _replicas.Spec.PublishNotReadyAddresses.ShouldEqual(false);
    [Fact] void should_select_the_pods_of_the_application() => _replicas.Spec.Selector.ShouldEqual(_application.Spec.Selector);
    [Fact] void should_serve_the_ports_of_the_application() => _replicas.Spec.Ports.Select(port => port.Name).ShouldEqual(_application.Spec.Ports.Select(port => port.Name));
    [Fact] void should_keep_the_service_of_the_application() => _application.Spec.ClusterIP.ShouldBeNull();
    [Fact] void should_add_no_replica_service_by_default() => _unpinned.Services.Any(service => service.Metadata.Name == "crm-app-replicas").ShouldBeFalse();
}
#endif
