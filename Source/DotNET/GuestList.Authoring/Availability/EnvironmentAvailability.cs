// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// What a product declares about its availability in one environment, as it has reported it.
/// </summary>
/// <param name="Environment">The environment the product reported from.</param>
/// <param name="DeclaredAt">When the product last reported a change to it.</param>
/// <param name="EveryDeclaredAudienceGranted">Whether the environment grants every declared audience to everyone, whatever the operator decided.</param>
/// <param name="Audiences">The audiences declared, in the order of their names.</param>
/// <param name="Availabilities">The availability blocks declared, in the order of their names.</param>
/// <param name="Gates">The gates declared, in the order of their targets.</param>
/// <param name="ContextValues">The context values the conditions read, in the order of their scopes and names.</param>
/// <param name="Personas">The personas declared, in the order of their names.</param>
/// <param name="Rehearsals">The rehearsals declared with their presets, in the order of their names.</param>
/// <param name="RehearsalAccess">Who the declared rehearsals are there for, for each rehearsal that says so, in the order of their names.</param>
public record EnvironmentAvailability(
    EnvironmentName Environment,
    DateTimeOffset DeclaredAt,
    bool EveryDeclaredAudienceGranted,
    IEnumerable<AudienceDeclaration> Audiences,
    IEnumerable<AvailabilityBlockDeclaration> Availabilities,
    IEnumerable<GateDeclaration> Gates,
    IEnumerable<ContextValueDeclaration> ContextValues,
    IEnumerable<PersonaDeclaration> Personas,
    IEnumerable<RehearsalDeclaration> Rehearsals,
    IEnumerable<RehearsalAccessDeclaration> RehearsalAccess)
{
    /// <summary>
    /// Gets what an environment declares before the product has reported anything from it.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>An environment that declares nothing.</returns>
    public static EnvironmentAvailability Nothing(EnvironmentName environment) =>
        new(environment, DateTimeOffset.MinValue, false, [], [], [], [], [], [], []);
}
