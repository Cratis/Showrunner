// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Operations.Cluster;
using Cratis.Showrunner.Operations.given;
using Cratis.Showrunner.Operations.Pipeline;

namespace Cratis.Showrunner.Operations.Checks.for_NodeResourcesCheck;

public class when_the_kubelet_cannot_be_read : a_check
{
    protected override IWatchdogCheck Check => new NodeResourcesCheck(_reader, new NodeResourcesCheckOptions());

    void Establish()
    {
        _reader.Nodes.Add(new NodeInfo("silent", [new NodeCondition("Ready", "True")]) { AllocatableCpuMillis = 2000 });
        _reader.Nodes.Add(new NodeInfo("joining", [new NodeCondition("Ready", "True")]) { AllocatableCpuMillis = 2000, Created = _time.GetUtcNow() });
    }

    async Task Because() => await Run();

    [Fact] void should_say_that_the_disk_cannot_be_read() => Keys.ShouldContain("node:silent:stats");
    [Fact] void should_not_judge_a_node_that_has_only_just_joined() => Keys.Any(key => key.StartsWith("node:joining:", StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
