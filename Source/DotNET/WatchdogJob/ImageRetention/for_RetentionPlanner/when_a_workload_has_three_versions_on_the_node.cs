// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using static Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner.given.a_node;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner;

public class when_a_workload_has_three_versions_on_the_node : Specification
{
    RetentionPlan _default = default!;
    RetentionPlan _keeping_three = default!;

    void Because()
    {
        var workload = new ManagedWorkload("shop/web", null, [Revision(1, $"{App}:1"), Revision(2, $"{App}:2"), Revision(3, $"{App}:3")]);
        var images = new[] { Image("id-1", 100, $"{App}:1"), Image("id-2", 100, $"{App}:2"), Image("id-3", 100, $"{App}:3") };
        _default = RetentionPlanner.Plan([workload], [], images, 2);
        _keeping_three = RetentionPlanner.Plan([workload with { Keep = 3 }], [], images, 2);
    }

    [Fact] void should_remove_only_the_oldest_by_default() => Removed(_default).ShouldEqualInOrder(["id-1"]);
    [Fact] void should_count_the_two_that_stay() => _default.Kept.ShouldEqual(2);
    [Fact] void should_keep_all_three_when_the_workload_asks_for_three() => Removed(_keeping_three).ShouldBeEmpty();
}
#endif
