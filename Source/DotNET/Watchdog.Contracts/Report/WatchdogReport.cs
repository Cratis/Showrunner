// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Report;

/// <summary>
/// What the last run of the watchdog job left for the operator: when it ran, whether it completed, and the findings that are open. The job writes
/// it to a ConfigMap and the operator reads it and publishes what changed. It is plain data, so it is not an event.
/// </summary>
/// <param name="StartedAt">When the run started.</param>
/// <param name="CompletedAt">When the run completed, or <see langword="null"/> when it did not.</param>
/// <param name="Failure">Why the run did not complete, redacted, or <see langword="null"/> when it did.</param>
/// <param name="Findings">The findings that are open after the run.</param>
public sealed record WatchdogReport(DateTimeOffset StartedAt, DateTimeOffset? CompletedAt, string? Failure, IReadOnlyList<ReportedFinding> Findings)
{
    /// <summary>
    /// The key of the ConfigMap the report is kept under.
    /// </summary>
    public const string Key = "report";

    /// <summary>
    /// Gets a value indicating whether the run completed.
    /// </summary>
    public bool Completed => CompletedAt is not null;
}
