// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob;

internal static partial class JobLogMessages
{
    [LoggerMessage(LogLevel.Error, "configuration: {Problem}")]
    internal static partial void ConfigurationProblem(this ILogger logger, string problem);

    [LoggerMessage(LogLevel.Error, "{Reason}")]
    internal static partial void NotInACluster(this ILogger logger, string reason);

    [LoggerMessage(LogLevel.Warning, "the check '{Check}' is not one the native job runs; it is ignored")]
    internal static partial void UnsupportedCheck(this ILogger logger, string check);

    [LoggerMessage(LogLevel.Information, "report written: {Findings} open findings, completed: {Completed}")]
    internal static partial void Reported(this ILogger logger, int findings, bool completed);

    [LoggerMessage(LogLevel.Error, "the report could not be written ({Kind})")]
    internal static partial void ReportFailed(this ILogger logger, string kind);
}
