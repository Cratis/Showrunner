// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Operations.Alerts;
using Cratis.Showrunner.Operations.Cluster;
using Cratis.Showrunner.Operations.given;
using Cratis.Showrunner.Operations.Pipeline;

namespace Cratis.Showrunner.Operations.Checks.for_NodeResourcesCheck;

public class when_a_node_fills_up : a_check
{
    const long Gi = 1L << 30;

    protected override IWatchdogCheck Check => new NodeResourcesCheck(_reader, new NodeResourcesCheckOptions());

    void Establish()
    {
        foreach (var name in new[] { "fine", "near", "full", "image" })
        {
            _reader.Nodes.Add(new NodeInfo(name, [new NodeCondition("Ready", "True")]) { AllocatableCpuMillis = 2000 });
        }

        _reader.NodeDisks["fine"] = new NodeStats(100 * Gi, 50 * Gi, 0, 0);
        _reader.NodeDisks["near"] = new NodeStats(100 * Gi, 84 * Gi, 0, 0);
        _reader.NodeDisks["full"] = new NodeStats(100 * Gi, 92 * Gi, 0, 0);
        _reader.NodeDisks["image"] = new NodeStats(100 * Gi, 30 * Gi, 100 * Gi, 88 * Gi);
    }

    async Task Because() => await Run();

    [Fact] void should_not_report_a_node_with_room() => Keys.ShouldNotContain("node:fine:disk");
    [Fact] void should_warn_above_eighty_percent() => _findings.First(finding => finding.Key == "node:near:disk").Severity.ShouldEqual(AlertSeverity.Warning);
    [Fact] void should_say_how_full_it_is() => _findings.First(finding => finding.Key == "node:near:disk").Text.ShouldContain("84.0% full (84Gi of 100Gi)");
    [Fact] void should_be_critical_above_ninety_percent() => _findings.First(finding => finding.Key == "node:full:disk").Severity.ShouldEqual(AlertSeverity.Critical);
    [Fact] void should_judge_the_fuller_of_the_root_and_the_image_disk() => _findings.First(finding => finding.Key == "node:image:disk").Text.ShouldContain("image disk is 88.0% full");
}
#endif
