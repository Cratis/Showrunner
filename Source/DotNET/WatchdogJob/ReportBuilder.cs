// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Operations.Alerts;
using Cratis.Showrunner.Operations.Pipeline;
using Cratis.Showrunner.Operations.State;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.WatchdogJob;

/// <summary>
/// Decides what a run leaves for the operator. A run that completed reports the findings that are open; a run that did not keeps the findings of
/// the last report that did, because not knowing is not the same as nothing being wrong, and says why it failed.
/// </summary>
public static class ReportBuilder
{
    /// <summary>
    /// Builds the report of a run.
    /// </summary>
    /// <param name="started">When the run started.</param>
    /// <param name="finished">When the run ended.</param>
    /// <param name="failure">What stopped the run, or <see langword="null"/> when it completed.</param>
    /// <param name="confirmed">The findings the run confirmed.</param>
    /// <param name="state">The state the run saved, which says when each open finding was first seen.</param>
    /// <param name="previous">The report of the run before, or <see langword="null"/> when there is none.</param>
    /// <returns>The report.</returns>
    public static WatchdogReport Build(DateTimeOffset started, DateTimeOffset finished, Exception? failure, IReadOnlyDictionary<string, Finding> confirmed, AlertStateSnapshot state, WatchdogReport? previous)
    {
        if (failure is not null)
        {
            return new WatchdogReport(started, null, $"{failure.GetType().Name}: {Redaction.Summarize(failure.Message)}", previous?.Findings ?? []);
        }

        // A finding the run confirmed but the state does not hold was held back (a node summary that has not failed often enough), so it is not open yet.
        var open = confirmed
            .Where(entry => state.FirstSeen.ContainsKey(entry.Key))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new ReportedFinding(entry.Key, entry.Value.Severity.ToString(), Redaction.Summarize(entry.Value.Text), state.FirstSeen[entry.Key]))
            .ToList();
        return new WatchdogReport(started, finished, null, open);
    }
}
