// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.Watchdog.Contracts.Systems;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Finds out which systems an environment runs from the Performances of its Production and the Deployments beside them.
/// </summary>
public static class SystemsDetection
{
    /// <summary>
    /// Works out what a Production runs.
    /// </summary>
    /// <param name="performances">The Performances in the namespace of the Production.</param>
    /// <param name="production">The name of the Production.</param>
    /// <param name="identityDeployed">Whether a Deployment declares itself the Cratis Identity of the environment.</param>
    /// <returns>What was found.</returns>
    public static DetectedSystems Detect(IEnumerable<Performance> performances, string production, bool identityDeployed)
    {
        var mine = performances
            .Where(performance => string.Equals(performance.Spec.ProductionRef?.Name, production, StringComparison.Ordinal))
            .OrderBy(performance => performance.Metadata.Name, StringComparer.Ordinal)
            .ToList();

        var lobby = mine.Where(performance => performance.Spec.Onboarding.Enabled).Select(LobbyOf).FirstOrDefault();
        var identity = identityDeployed || mine.Exists(performance => performance.Spec.Identity.Enabled);
        return new(lobby, identity);
    }

    static LobbyDetected LobbyOf(Performance performance) =>
        new(
            PublicEndpoint.AddressOf(performance.Spec),
            OnboardingIdentity.LobbyAudienceOf(performance),
            performance.Spec.Onboarding is { SignUp: SignUpMode.CreateTenant, RegistrationEnabled: true });
}
