// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text.Json;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_WorkloadReader;

public class when_reading_the_cluster : Specification
{
    const string Deployments = """
        {"items":[
          {"metadata":{"namespace":"keldakraft","name":"web","annotations":{"showrunner.cratis.io/image-retention":"3"}}},
          {"metadata":{"namespace":"keldakraft","name":"jobs","annotations":{"showrunner.cratis.io/image-retention":"zero"}}}
        ]}
        """;

    const string ReplicaSets = """
        {"items":[
          {"metadata":{"namespace":"keldakraft","name":"web-a","annotations":{"deployment.kubernetes.io/revision":"4"},"ownerReferences":[{"kind":"Deployment","name":"web"}]},
           "spec":{"template":{"spec":{"containers":[{"image":"ghcr.io/x/web:4"}],"initContainers":[{"image":"ghcr.io/x/init:1"}]}}}},
          {"metadata":{"namespace":"keldakraft","name":"web-b","annotations":{"deployment.kubernetes.io/revision":"3"},"ownerReferences":[{"kind":"Deployment","name":"web"}]},
           "spec":{"template":{"spec":{"containers":[{"image":"ghcr.io/x/web:3"}]}}}},
          {"metadata":{"namespace":"keldakraft","name":"stray","annotations":{"deployment.kubernetes.io/revision":"1"},"ownerReferences":[{"kind":"Job","name":"x"}]},
           "spec":{"template":{"spec":{"containers":[{"image":"ghcr.io/x/stray:1"}]}}}}
        ]}
        """;

    const string Pods = """
        {"items":[
          {"spec":{"containers":[{"image":"ghcr.io/x/web:4"}]},"status":{"phase":"Running","containerStatuses":[{"image":"ghcr.io/x/web:4","imageID":"ghcr.io/x/web@sha256:aa"}]}},
          {"spec":{"containers":[{"image":"ghcr.io/x/old:1"}]},"status":{"phase":"Succeeded","containerStatuses":[{"image":"ghcr.io/x/old:1","imageID":"ghcr.io/x/old@sha256:bb"}]}}
        ]}
        """;

    IReadOnlyList<ManagedWorkload> _workloads = default!;
    IReadOnlyCollection<string> _running = default!;

    void Because()
    {
        using var deployments = JsonDocument.Parse(Deployments);
        using var replicaSets = JsonDocument.Parse(ReplicaSets);
        using var pods = JsonDocument.Parse(Pods);
        _workloads = WorkloadReader.Workloads(deployments.RootElement.Clone(), replicaSets.RootElement.Clone());
        _running = WorkloadReader.Running(pods.RootElement.Clone());
    }

    [Fact] void should_make_a_workload_of_each_deployment() => _workloads.Select(workload => workload.Name).ShouldEqualInOrder(["keldakraft/web", "keldakraft/jobs"]);
    [Fact] void should_read_the_retention_of_a_deployment() => _workloads[0].Keep.ShouldEqual(3);
    [Fact] void should_ignore_a_retention_that_is_not_a_positive_number() => _workloads[1].Keep.ShouldBeNull();
    [Fact] void should_give_a_deployment_the_replica_sets_it_owns_with_their_revision() => _workloads[0].Revisions.Select(revision => revision.Number).Order().ShouldEqualInOrder([3L, 4L]);
    [Fact] void should_read_the_containers_and_init_containers_of_a_revision() => _workloads[0].Revisions.Single(revision => revision.Number == 4).Images.ShouldEqualInOrder(["ghcr.io/x/web:4", "ghcr.io/x/init:1"]);
    [Fact] void should_leave_out_a_replica_set_no_deployment_owns() => _workloads.SelectMany(workload => workload.Revisions).SelectMany(revision => revision.Images).ShouldNotContain("ghcr.io/x/stray:1");
    [Fact] void should_report_the_image_and_the_image_id_of_a_running_container() => _running.ShouldContain("ghcr.io/x/web@sha256:aa");
    [Fact] void should_not_count_a_pod_that_has_finished() => _running.ShouldNotContain("ghcr.io/x/old:1");
}
#endif
