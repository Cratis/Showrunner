// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// Everything a product declares in one environment, each thing as the fact that declares it, keyed by what identifies it.
/// It is either what the product declares now or what it last reported, and the two are compared to know what to report.
/// </summary>
/// <param name="EveryDeclaredAudienceGranted">Whether the environment grants every declared audience to everyone.</param>
/// <param name="Parts">The parts of the application, by path.</param>
/// <param name="Audiences">The audiences the model declares, by name.</param>
/// <param name="Blocks">The availability blocks the model declares, by name.</param>
/// <param name="Gates">The gates the model declares, by target.</param>
/// <param name="ContextValues">The context values the model provides, by <see cref="KeyOf(string, string)"/>.</param>
/// <param name="Personas">The personas the model declares, by name.</param>
/// <param name="Rehearsals">The rehearsals the application declares, by <see cref="Contracts.Audiences.RehearsalName.Key"/>.</param>
/// <param name="Systems">The systems that call the product, by client id.</param>
public record Declarations(
    bool EveryDeclaredAudienceGranted,
    IReadOnlyDictionary<string, DeclaredPart> Parts,
    IReadOnlyDictionary<string, AudienceDeclared> Audiences,
    IReadOnlyDictionary<string, AvailabilityBlockDeclared> Blocks,
    IReadOnlyDictionary<string, GateDeclared> Gates,
    IReadOnlyDictionary<string, ContextValueDeclared> ContextValues,
    IReadOnlyDictionary<string, PersonaDeclared> Personas,
    IReadOnlyDictionary<string, RehearsalDeclared> Rehearsals,
    IReadOnlyDictionary<string, SystemDeclared> Systems)
{
    /// <summary>
    /// Gets declarations that declare nothing.
    /// </summary>
    public static Declarations None { get; } = new(
        false,
        new Dictionary<string, DeclaredPart>(),
        new Dictionary<string, AudienceDeclared>(),
        new Dictionary<string, AvailabilityBlockDeclared>(),
        new Dictionary<string, GateDeclared>(),
        new Dictionary<string, ContextValueDeclared>(),
        new Dictionary<string, PersonaDeclared>(),
        new Dictionary<string, RehearsalDeclared>(),
        new Dictionary<string, SystemDeclared>());

    /// <summary>
    /// Gets whether the model or the application declares anything: an audience, a block, a gate, a context value, a persona
    /// or a rehearsal.
    /// </summary>
    public bool DeclaresModel =>
        Audiences.Count > 0 || Blocks.Count > 0 || Gates.Count > 0 || ContextValues.Count > 0 || Personas.Count > 0 || Rehearsals.Count > 0;

    /// <summary>
    /// Gets whether nothing at all is declared.
    /// </summary>
    public bool IsEmpty => !EveryDeclaredAudienceGranted && Parts.Count == 0 && Systems.Count == 0 && !DeclaresModel;

    /// <summary>
    /// Gets the key a context value is identified by: its name at its scope.
    /// </summary>
    /// <param name="scope">The scope, as a dotted path.</param>
    /// <param name="name">The name.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(string scope, string name) => $"{scope}\n{name}";

    /// <summary>
    /// Takes what the model declares from other declarations, keeping the parts and the systems of these.
    /// </summary>
    /// <param name="other">The declarations to take the model from.</param>
    /// <returns>The declarations.</returns>
    public Declarations WithModelOf(Declarations other) =>
        this with
        {
            EveryDeclaredAudienceGranted = other.EveryDeclaredAudienceGranted,
            Audiences = other.Audiences,
            Blocks = other.Blocks,
            Gates = other.Gates,
            ContextValues = other.ContextValues,
            Personas = other.Personas,
            Rehearsals = other.Rehearsals
        };
}
