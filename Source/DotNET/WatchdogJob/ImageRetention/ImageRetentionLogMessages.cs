// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

internal static partial class ImageRetentionLogMessages
{
    [LoggerMessage(LogLevel.Information, "image retention started on node {Node}: keep {Keep} versions, every {Interval}, dry run: {DryRun}")]
    internal static partial void Started(this ILogger logger, string node, int keep, string interval, bool dryRun);

    [LoggerMessage(LogLevel.Warning, "the operator runs no workload with a history; nothing is removed")]
    internal static partial void NothingManaged(this ILogger logger);

    [LoggerMessage(LogLevel.Information, "{Remove} images are not kept, {Kept} are, in {Repositories} repositories (keep {Keep}, dry run: {DryRun})")]
    internal static partial void Planned(this ILogger logger, int remove, int kept, int repositories, int keep, bool dryRun);

    [LoggerMessage(LogLevel.Information, "would remove {Image} ({Size} bytes): {Reason}")]
    internal static partial void WouldRemove(this ILogger logger, string image, long size, string reason);

    [LoggerMessage(LogLevel.Information, "removed {Image} ({Size} bytes): {Reason}")]
    internal static partial void Removed(this ILogger logger, string image, long size, string reason);

    [LoggerMessage(LogLevel.Warning, "{Image} could not be removed: {Reason}")]
    internal static partial void RemoveFailed(this ILogger logger, string image, string reason);

    [LoggerMessage(LogLevel.Information, "pass finished: removed {Removed}, failed {Failed}, freed {Freed} bytes")]
    internal static partial void Finished(this ILogger logger, int removed, int failed, long freed);

    [LoggerMessage(LogLevel.Warning, "the pass was abandoned and nothing more was removed: {Reason}")]
    internal static partial void Abandoned(this ILogger logger, string reason);
}
