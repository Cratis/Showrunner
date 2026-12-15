// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text.Json;
using Cratis.Showrunner.Operations.Cluster;

namespace Cratis.Showrunner.Operations.Kubernetes.Rest.for_ClusterJson;

public class when_reading_pods_and_jobs : Specification
{
    const string Pods = """{"items":[{"metadata":{"namespace":"shop","name":"web-1","creationTimestamp":"2026-12-15T10:00:00Z","labels":{"app":"web"}},"spec":{"nodeName":"n1","volumes":[{"persistentVolumeClaim":{"claimName":"data"}},{"emptyDir":{}}]},"status":{"phase":"Running","podIP":"10.0.0.5","conditions":[{"type":"Ready","status":"False"}],"containerStatuses":[{"name":"web","ready":false,"restartCount":7,"state":{"waiting":{"reason":"CrashLoopBackOff"}}}]}}]}""";
    const string Jobs = """{"items":[{"metadata":{"name":"watchdog-1","ownerReferences":[{"kind":"CronJob","name":"watchdog"}]},"status":{"startTime":"2026-12-15T10:00:00Z","conditions":[{"type":"Failed","status":"True","reason":"DeadlineExceeded","message":"too slow"}]}}]}""";

    IReadOnlyList<PodInfo> _pods = [];
    IReadOnlyList<JobInfo> _jobs = [];

    void Because()
    {
        _pods = ClusterJson.Pods(JsonElement.Parse(Pods));
        _jobs = ClusterJson.Jobs(JsonElement.Parse(Jobs));
    }

    [Fact] void should_read_where_the_pod_is() => (_pods[0].Namespace, _pods[0].Name, _pods[0].NodeName, _pods[0].PodIp).ShouldEqual(("shop", "web-1", "n1", "10.0.0.5"));
    [Fact] void should_read_that_it_is_not_ready() => _pods[0].Ready.ShouldBeFalse();
    [Fact] void should_read_why_the_container_waits() => (_pods[0].Containers[0].WaitingReason, _pods[0].Containers[0].RestartCount).ShouldEqual(("CrashLoopBackOff", 7));
    [Fact] void should_read_only_the_volumes_that_are_claims() => _pods[0].Claims!.ShouldContainOnly("data");
    [Fact] void should_read_the_cronjob_that_owns_a_job() => _jobs[0].OwnerCronJobs.ShouldContainOnly("watchdog");
    [Fact] void should_read_why_a_job_failed() => (_jobs[0].Failed, _jobs[0].FailureReason, _jobs[0].FailureMessage).ShouldEqual((true, "DeadlineExceeded", "too slow"));
}
#endif
