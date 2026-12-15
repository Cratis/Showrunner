// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Showrunner.Watchdog.Contracts.Findings;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Decides what changed between what the watchdog job reported and what the operator has published, so only changes become facts. A finding that
/// stays open is published once, and a healthy watchdog publishes nothing: the log is permanent, and nothing that is the same as before belongs in it.
/// </summary>
public static class WatchdogDiff
{
    /// <summary>
    /// The status of a watchdog that is working.
    /// </summary>
    public const string Healthy = "Healthy";

    /// <summary>
    /// The status of a watchdog whose last run did not complete.
    /// </summary>
    public const string Failing = "Failing";

    /// <summary>
    /// The status of a watchdog that has not completed a run for three intervals.
    /// </summary>
    public const string Silent = "Silent";

    /// <summary>
    /// Compares a report with what has been published.
    /// </summary>
    /// <param name="watchdog">The name of the watchdog the facts carry.</param>
    /// <param name="report">The report the job left, or <see langword="null"/> when it has not left one.</param>
    /// <param name="published">What has been published.</param>
    /// <param name="now">The current time.</param>
    /// <param name="interval">How often the job runs.</param>
    /// <returns>The facts to publish, and the state to remember once they are.</returns>
    public static (IReadOnlyList<WatchdogFact> Facts, WatchdogPublished State) Compute(string watchdog, WatchdogReport? report, WatchdogPublished published, DateTimeOffset now, TimeSpan interval)
    {
        if (report is null)
        {
            return ([], published);
        }

        var facts = new List<WatchdogFact>();
        var open = new Dictionary<string, WatchdogOpenFinding>(published.Open, StringComparer.Ordinal);

        foreach (var finding in report.Findings)
        {
            var asPublished = WatchdogOpenFinding.From(finding);
            if (open.TryGetValue(finding.Key, out var known) && known == asPublished)
            {
                continue;
            }

            facts.Add(new WatchdogFact(
                $"{watchdog}:raised:{finding.Key}:{Stamp(finding.FirstSeen)}:{finding.Severity}",
                new WatchdogFindingRaised(watchdog, finding.Key, finding.Severity, finding.Summary, finding.FirstSeen)));
            open[finding.Key] = asPublished;
        }

        // A run that did not complete carries the open findings of the run before it, so it never resolves one: not knowing is not being healthy.
        if (report.Completed)
        {
            var still = report.Findings.Select(finding => finding.Key).ToHashSet(StringComparer.Ordinal);
            foreach (var (key, was) in open.Where(entry => !still.Contains(entry.Key)).OrderBy(entry => entry.Key, StringComparer.Ordinal).ToList())
            {
                facts.Add(new WatchdogFact(
                    $"{watchdog}:recovered:{key}:{Stamp(was.FirstSeen)}",
                    new WatchdogFindingRecovered(watchdog, key, was.FirstSeen, report.CompletedAt!.Value)));
                open.Remove(key);
            }
        }

        var status = StatusOf(report, now, interval);
        var announced = published.Status ?? Healthy;
        if (status != announced)
        {
            var reason = status switch
            {
                Failing => report.Failure ?? "the last run did not complete",
                Silent => $"no run has completed since {report.CompletedAt?.UtcDateTime.ToString("u", CultureInfo.InvariantCulture) ?? "the watchdog started"}",
                _ => "the last run completed"
            };

            // Named by the report and not by the clock, so a retry after a crash names the same fact.
            facts.Add(new WatchdogFact($"{watchdog}:status:{status}:{Stamp(report.CompletedAt ?? report.StartedAt)}", new WatchdogStatusChanged(watchdog, status, reason, now)));
        }

        return (facts, new WatchdogPublished(status == Healthy ? null : status, open));
    }

    /// <summary>
    /// Gets the status a report says the watchdog has.
    /// </summary>
    /// <param name="report">The report.</param>
    /// <param name="now">The current time.</param>
    /// <param name="interval">How often the job runs.</param>
    /// <returns>The status.</returns>
    public static string StatusOf(WatchdogReport report, DateTimeOffset now, TimeSpan interval)
    {
        if (!report.Completed)
        {
            return now - report.StartedAt > WatchdogSchedule.SilenceAfter(interval) ? Silent : Failing;
        }

        return now - report.CompletedAt!.Value > WatchdogSchedule.SilenceAfter(interval) ? Silent : Healthy;
    }

    static string Stamp(DateTimeOffset time) => time.UtcTicks.ToString(CultureInfo.InvariantCulture);
}
