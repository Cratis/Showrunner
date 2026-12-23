// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using static Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner.given.a_node;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner;

public class when_an_old_version_is_still_running_or_not_managed : Specification
{
    RetentionPlan _plan = default!;

    void Because()
    {
        var workload = new ManagedWorkload("shop/web", null, [Revision(1, $"{App}:1"), Revision(2, $"{App}:2"), Revision(3, $"{App}:3"), Revision(4, $"{App}:4")]);
        var images = new[]
        {
            Image("id-1", 100, $"{App}:1"),
            Image("id-2", 100, $"{App}:2"),
            Image("id-3", 100, $"{App}:3"),
            Image("id-4", 100, $"{App}:4"),
            Image("id-pause", 1, "registry.k8s.io/pause:3.9"),
            Image("id-other", 1, "ghcr.io/someone/else:9"),
        };

        // A pod of another Deployment still runs version 2 on this node.
        _plan = RetentionPlanner.Plan([workload], [$"{App}:2"], images, 2);
    }

    [Fact] void should_remove_the_old_versions_nothing_uses() => Removed(_plan).ShouldEqualInOrder(["id-1"]);
    [Fact] void should_keep_the_version_a_container_runs() => Removed(_plan).ShouldNotContain("id-2");
    [Fact] void should_never_touch_a_repository_the_operator_does_not_run() => Removed(_plan).ShouldNotContain("id-pause");
    [Fact] void should_not_touch_the_image_of_another_owner() => Removed(_plan).ShouldNotContain("id-other");
}
#endif
