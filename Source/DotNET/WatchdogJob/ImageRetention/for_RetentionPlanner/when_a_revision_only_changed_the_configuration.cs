// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using static Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner.given.a_node;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner;

public class when_a_revision_only_changed_the_configuration : Specification
{
    RetentionPlan _plan = default!;
    RetentionPlan _without_history = default!;
    RetentionPlan _two_workloads = default!;

    void Because()
    {
        // Revisions 2 and 3 run the same image (a configuration revision changed), so version 1 is still the previous version.
        var workload = new ManagedWorkload("shop/web", null, [Revision(1, $"{App}:1"), Revision(2, $"{App}:2"), Revision(3, $"{App}:2"), Revision(0, $"{App}:0")]);
        var images = new[] { Image("id-0", 1, $"{App}:0"), Image("id-1", 100, $"{App}:1"), Image("id-2", 100, $"{App}:2") };
        _plan = RetentionPlanner.Plan([workload], [], images, 2);
        _without_history = RetentionPlanner.Plan([], [], images, 2);

        // Two Deployments run the same repository: each keeps its own two newest versions.
        var other = new ManagedWorkload("shop/jobs", null, [Revision(5, $"{App}:1")]);
        _two_workloads = RetentionPlanner.Plan([workload, other], [], images, 2);
    }

    [Fact] void should_count_the_repeated_image_as_one_version_and_keep_the_one_before() => Removed(_plan).ShouldEqualInOrder(["id-0"]);
    [Fact] void should_remove_nothing_when_the_operator_runs_nothing() => _without_history.Remove.ShouldBeEmpty();
    [Fact] void should_keep_what_any_workload_keeps() => Removed(_two_workloads).ShouldEqualInOrder(["id-0"]);
}
#endif
