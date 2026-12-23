// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_RetentionPlanner.given;

public static class a_node
{
    public const string App = "ghcr.io/keldakraft/app";
    public const string Engine = "ghcr.io/keldakraft/engine";

    public static WorkloadRevision Revision(long number, params string[] images) => new(number, images);

    public static NodeImage Image(string id, long size, params string[] tags) => new(id, tags, [], size);

    public static IReadOnlyList<string> Removed(RetentionPlan plan) => [.. plan.Remove.Select(removal => removal.Image.Id).Order(StringComparer.Ordinal)];
}
#endif
