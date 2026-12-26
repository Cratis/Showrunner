// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Watchdog.Contracts.Systems;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// What the operator found an environment runs that its operator-side tooling wants to know about, and what was published of it.
/// </summary>
/// <param name="Lobby">The onboarding lobby, or null when the environment has none.</param>
/// <param name="Identity">Whether the environment runs its own Cratis Identity.</param>
/// <param name="Generation">How many times what was published has changed, which keeps a fact that comes back (a lobby that is removed and added again) from being taken for the one published before.</param>
public record DetectedSystems(LobbyDetected? Lobby, bool Identity, int Generation = 0)
{
    /// <summary>
    /// The key of the state in its ConfigMap.
    /// </summary>
    public const string Key = "systems.json";

    /// <summary>
    /// The label that says a Deployment is the Cratis Identity of the environment, for an Identity that no Performance runs.
    /// </summary>
    public const string IdentityLabel = "showrunner.cratis.io/system";

    /// <summary>
    /// The value of <see cref="IdentityLabel"/> on such a Deployment.
    /// </summary>
    public const string IdentityValue = "identity";

    /// <summary>
    /// Nothing found, which is also what has been published before anything was.
    /// </summary>
    public static readonly DetectedSystems None = new(null, false);

    /// <summary>
    /// Parses the state kept in the ConfigMap.
    /// </summary>
    /// <param name="json">The text, or null when nothing was kept.</param>
    /// <returns>What was published, <see cref="None"/> when nothing was or it cannot be read.</returns>
    public static DetectedSystems Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return None;
        }

        try
        {
            return JsonSerializer.Deserialize<DetectedSystems>(json) ?? None;
        }
        catch (JsonException)
        {
            return None;
        }
    }

    /// <summary>
    /// Writes the state to keep in the ConfigMap.
    /// </summary>
    /// <returns>The text.</returns>
    public string ToJson() => JsonSerializer.Serialize(this);
}
