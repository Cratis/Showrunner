// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// What the operator has already published: the status it last announced and the findings it has opened. It is how the operator tells a change from
/// something it said before, so a finding that stays open is said once. It is kept in a ConfigMap, and it is small because it holds only what is open.
/// </summary>
/// <param name="Status">The status last announced, or <see langword="null"/> when none was, which is the same as healthy.</param>
/// <param name="Open">The findings that are open, by key.</param>
public record WatchdogPublished(string? Status, IReadOnlyDictionary<string, WatchdogOpenFinding> Open)
{
    /// <summary>
    /// The key of the ConfigMap the state is kept under.
    /// </summary>
    public const string Key = "published";

    /// <summary>
    /// Gets the state of a watchdog that announced it is healthy and has nothing open.
    /// </summary>
    public static WatchdogPublished Announced { get; } = new(WatchdogDiff.Healthy, new Dictionary<string, WatchdogOpenFinding>(StringComparer.Ordinal));

    /// <summary>
    /// Gets the state of an operator that has published nothing.
    /// </summary>
    public static WatchdogPublished Nothing { get; } = new(null, new Dictionary<string, WatchdogOpenFinding>(StringComparer.Ordinal));

    /// <summary>
    /// Reads the state. Text that is missing or unreadable is the same as nothing published.
    /// </summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The state.</returns>
    public static WatchdogPublished Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Nothing;
        }

        try
        {
            return JsonSerializer.Deserialize(json, WatchdogPublishedJson.Default.WatchdogPublished) ?? Nothing;
        }
        catch (JsonException)
        {
            return Nothing;
        }
    }

    /// <summary>
    /// Writes the state.
    /// </summary>
    /// <returns>The JSON.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, WatchdogPublishedJson.Default.WatchdogPublished);
}
