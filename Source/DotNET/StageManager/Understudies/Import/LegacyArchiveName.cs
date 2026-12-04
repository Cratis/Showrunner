// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;

namespace Cratis.Showrunner.StageManager.Understudies.Import;

/// <summary>
/// Reads the name of an archive made by the rolling backup script that preceded the Understudy: <c>{scope}/{year}/hour-HH.tgz</c> and its day, week and month
/// siblings, and <c>{scope}/{year}.tgz</c> for a completed year. A scope is a service, or a service and a tenant.
/// </summary>
/// <param name="Scope">The scope the archive belongs to, such as <c>Studio</c> or <c>Studio/acme</c>.</param>
/// <param name="Slot">The rolling slot it fills, such as <c>hour-03</c>, or the year for an annual archive.</param>
public partial record LegacyArchiveName(string Scope, string Slot)
{
    [GeneratedRegex(@"^(?<scope>[^/]+(?:/[^/]+)?)/\d{4}/(?<slot>hour-\d{2}|day-[a-z]{3}|week-\d{2}|month-\d{2})\.tgz$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RollingSlot { get; }

    [GeneratedRegex(@"^(?<scope>[^/]+(?:/[^/]+)?)/(?<year>\d{4})\.tgz$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex AnnualSlot { get; }

    /// <summary>
    /// Reads the key of an object.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The name, or null when the key is not a legacy archive (key sidecars, partial uploads, state files and anything else).</returns>
    public static LegacyArchiveName? From(string key)
    {
        var rolling = RollingSlot.Match(key);
        if (rolling.Success)
        {
            return new(rolling.Groups["scope"].Value, rolling.Groups["slot"].Value);
        }

        var annual = AnnualSlot.Match(key);
        return annual.Success ? new(annual.Groups["scope"].Value, annual.Groups["year"].Value) : null;
    }
}
