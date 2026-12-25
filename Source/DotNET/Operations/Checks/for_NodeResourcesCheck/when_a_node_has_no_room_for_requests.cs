// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Operations.Cluster;
using Cratis.Showrunner.Operations.given;
using Cratis.Showrunner.Operations.Pipeline;

namespace Cratis.Showrunner.Operations.Checks.for_NodeResourcesCheck;

public class when_a_node_has_no_room_for_requests : a_check
{
    const long Gi = 1L << 30;

    protected override IWatchdogCheck Check => new NodeResourcesCheck(_reader, new NodeResourcesCheckOptions());

    void Establish()
    {
        _reader.Nodes.Add(new NodeInfo("busy", [new NodeCondition("Ready", "True")]) { AllocatableCpuMillis = 2000 });
        _reader.Nodes.Add(new NodeInfo("roomy", [new NodeCondition("Ready", "True")]) { AllocatableCpuMillis = 2000 });
        _reader.NodeDisks["busy"] = new NodeStats(100 * Gi, 10 * Gi, 0, 0);
        _reader.NodeDisks["roomy"] = new NodeStats(100 * Gi, 10 * Gi, 0, 0);
        _reader.Pods.Add(Pod("a", "busy", "Running", 1000));
        _reader.Pods.Add(Pod("b", "busy", "Running", 850));
        _reader.Pods.Add(Pod("done", "busy", "Succeeded", 500));
        _reader.Pods.Add(Pod("c", "roomy", "Running", 1000));
    }

    static PodInfo Pod(string name, string node, string phase, long cpu) => new("shop", name, phase, null, [], NodeName: node) { CpuRequestMillis = cpu };

    async Task Because() => await Run();

    [Fact] void should_warn_when_the_requests_pass_ninety_percent() => Keys.ShouldContain("node:busy:cpu-requests");
    [Fact] void should_count_what_is_requested_not_what_is_used() => _findings.First(finding => finding.Key == "node:busy:cpu-requests").Text.ShouldContain("92.5% of its CPU (1850m of 2000m)");
    [Fact] void should_not_count_a_pod_that_has_finished() => _findings.First(finding => finding.Key == "node:busy:cpu-requests").Text.ShouldNotContain("2350m");
    [Fact] void should_not_report_a_node_with_room() => Keys.ShouldNotContain("node:roomy:cpu-requests");
}
#endif
