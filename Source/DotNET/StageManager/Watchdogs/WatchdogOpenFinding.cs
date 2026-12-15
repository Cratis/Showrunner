// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// An open finding as published.
/// </summary>
/// <param name="Severity">The severity it was published with.</param>
/// <param name="FirstSeen">When it was first seen.</param>
public record WatchdogOpenFinding(string Severity, DateTimeOffset FirstSeen)
{
    /// <summary>
    /// Creates one from a finding of a report.
    /// </summary>
    /// <param name="finding">The finding.</param>
    /// <returns>The open finding.</returns>
    public static WatchdogOpenFinding From(ReportedFinding finding) => new(finding.Severity, finding.FirstSeen);
}
