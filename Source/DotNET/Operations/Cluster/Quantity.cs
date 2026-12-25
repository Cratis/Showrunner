// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace Cratis.Showrunner.Operations.Cluster;

/// <summary>
/// Reads the Kubernetes quantities the checks compare.
/// </summary>
public static class Quantity
{
    /// <summary>
    /// Reads a CPU quantity (<c>250m</c>, <c>2</c>, <c>0.5</c>) as millicores.
    /// </summary>
    /// <param name="value">The quantity, or null.</param>
    /// <returns>The millicores, or 0 when it is empty or not a CPU quantity.</returns>
    public static long CpuMillis(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }

        var text = value.Trim();
        if (text.EndsWith('m'))
        {
            return long.TryParse(text[..^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var millis) ? millis : 0;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var cores) ? (long)Math.Round(cores * 1000, MidpointRounding.AwayFromZero) : 0;
    }
}
