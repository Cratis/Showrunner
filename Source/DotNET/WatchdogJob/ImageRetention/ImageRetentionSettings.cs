// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// What the image retention of a node is told by the chart, through the environment of its pod.
/// </summary>
/// <param name="Node">The node the pod runs on.</param>
/// <param name="Keep">How many versions of a workload's images to keep when its Performance does not say.</param>
/// <param name="Interval">How long to wait between two passes.</param>
/// <param name="DryRun">Whether to log what would be removed and remove nothing.</param>
/// <param name="Socket">The socket of the container runtime.</param>
/// <param name="Once">Whether to make one pass and stop, which is for trying it by hand.</param>
public sealed record ImageRetentionSettings(string Node, int Keep, TimeSpan Interval, bool DryRun, string Socket, bool Once)
{
    /// <summary>
    /// The variable that names the node. The chart fills it from the pod's own spec.
    /// </summary>
    public const string NodeVariable = "NODE_NAME";

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidOperationException">A value is missing or is not what it should be. The message names the variable, never its value.</exception>
    public static ImageRetentionSettings FromEnvironment(IReadOnlyDictionary<string, string> environment)
    {
        string Get(string name, string fallback) => environment.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : fallback;

        var node = Get(NodeVariable, string.Empty);
        if (node.Length == 0)
        {
            throw new InvalidOperationException($"{NodeVariable} is not set: the pod must be told which node it runs on");
        }

        if (!int.TryParse(Get("IMAGE_RETENTION_KEEP", "2"), NumberStyles.None, CultureInfo.InvariantCulture, out var keep) || keep < 1)
        {
            throw new InvalidOperationException("IMAGE_RETENTION_KEEP must be a whole number of at least 1");
        }

        var interval = Get("IMAGE_RETENTION_INTERVAL", "10m");
        if (!TryParseInterval(interval, out var span))
        {
            throw new InvalidOperationException("IMAGE_RETENTION_INTERVAL must be whole minutes or hours, such as 10m or 1h");
        }

        return new ImageRetentionSettings(
            node,
            keep,
            span,
            string.Equals(Get("IMAGE_RETENTION_DRY_RUN", "false"), "true", StringComparison.OrdinalIgnoreCase),
            Get("IMAGE_RETENTION_SOCKET", "/run/containerd/containerd.sock"),
            string.Equals(Get("IMAGE_RETENTION_ONCE", "false"), "true", StringComparison.OrdinalIgnoreCase));
    }

    static bool TryParseInterval(string text, out TimeSpan span)
    {
        span = default;
        if (text.Length < 2 || !int.TryParse(text[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var amount) || amount < 1)
        {
            return false;
        }

        span = text[^1] switch
        {
            'm' => TimeSpan.FromMinutes(amount),
            'h' => TimeSpan.FromHours(amount),
            _ => TimeSpan.Zero
        };
        return span > TimeSpan.Zero;
    }
}
