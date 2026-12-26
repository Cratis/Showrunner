// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Watchdogs;

internal static partial class WatchdogLogMessages
{
    [LoggerMessage(LogLevel.Error, "The watchdog is not scheduled: {Problem}")]
    internal static partial void ConfigurationProblem(this ILogger logger, string problem);

    [LoggerMessage(LogLevel.Information, "The watchdog {Name} is scheduled ({Schedule}).")]
    internal static partial void Scheduled(this ILogger logger, string name, string schedule);

    [LoggerMessage(LogLevel.Information, "Published {Count} fact(s) about the watchdog.")]
    internal static partial void Published(this ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "Published {Count} fact(s) about the systems the environment runs.")]
    internal static partial void PublishedSystems(this ILogger logger, int count);

    [LoggerMessage(LogLevel.Warning, "A pass over the watchdog failed ({Kind}).")]
    internal static partial void PassFailed(this ILogger logger, string kind);
}
