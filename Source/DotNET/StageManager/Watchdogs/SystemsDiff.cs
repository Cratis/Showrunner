// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Watchdog.Contracts.Systems;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Decides which facts about the systems of an environment are news, given what was published before.
/// </summary>
public static class SystemsDiff
{
    /// <summary>
    /// Works out what to publish. Nothing is published for what has not changed, so what the facts say can be relied on to be a change, never a heartbeat.
    /// </summary>
    /// <param name="found">What the environment runs now.</param>
    /// <param name="published">What was published before.</param>
    /// <returns>The facts to publish, in order, and the state to remember once they are published.</returns>
    public static (IReadOnlyList<WatchdogFact> Facts, DetectedSystems State) Compute(DetectedSystems found, DetectedSystems published)
    {
        var generation = published.Generation + 1;
        var facts = new List<WatchdogFact>();
        if (found.Lobby != published.Lobby)
        {
            facts.Add(found.Lobby is { } lobby
                ? new WatchdogFact($"lobby-{generation}", lobby)
                : new WatchdogFact($"lobby-gone-{generation}", new LobbyNoLongerDetected()));
        }

        if (found.Identity != published.Identity)
        {
            facts.Add(found.Identity
                ? new WatchdogFact($"identity-{generation}", new IdentityDetected())
                : new WatchdogFact($"identity-gone-{generation}", new IdentityNoLongerDetected()));
        }

        return (facts, facts.Count == 0 ? published : found with { Generation = generation });
    }
}
