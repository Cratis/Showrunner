// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Turns the interval of the watchdog into the schedule of its CronJob. A schedule is a cron expression, which can say "every N minutes" or "every N hours"
/// but not an arbitrary length of time, so only those are accepted: whole minutes from 1 to 59, and whole hours from 1 to 23.
/// </summary>
public static class WatchdogSchedule
{
    /// <summary>
    /// Reads an interval such as <c>5m</c> or <c>2h</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="interval">Receives the interval.</param>
    /// <returns>True when the text is an interval that has a schedule.</returns>
    public static bool TryParse(string text, out TimeSpan interval)
    {
        interval = TimeSpan.Zero;
        var trimmed = text.Trim();
        if (trimmed.Length < 2 || !int.TryParse(trimmed[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
        {
            return false;
        }

        switch (char.ToLowerInvariant(trimmed[^1]))
        {
            case 'm' when amount is >= 1 and <= 59:
                interval = TimeSpan.FromMinutes(amount);
                return true;

            case 'h' when amount is >= 1 and <= 23:
                interval = TimeSpan.FromHours(amount);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Gets the cron expression that runs at an interval.
    /// </summary>
    /// <param name="interval">An interval <see cref="TryParse"/> accepted.</param>
    /// <returns>The expression.</returns>
    public static string CronOf(TimeSpan interval) => interval.TotalMinutes < 60
        ? $"*/{(int)interval.TotalMinutes} * * * *"
        : $"0 */{(int)interval.TotalHours} * * *";

    /// <summary>
    /// Gets how long the operator waits after the last completed run before it says the watchdog is silent: three intervals, as the watchdog itself uses.
    /// </summary>
    /// <param name="interval">The interval.</param>
    /// <returns>The time.</returns>
    public static TimeSpan SilenceAfter(TimeSpan interval) => interval * 3;
}
