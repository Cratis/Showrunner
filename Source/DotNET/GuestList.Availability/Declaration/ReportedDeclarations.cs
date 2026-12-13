// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// Reads what a product last reported for an environment from the facts it reported, in the order it reported them.
/// </summary>
public static class ReportedDeclarations
{
    /// <summary>
    /// Gets the type of every fact a product reports about what it declares.
    /// </summary>
    public static IReadOnlyList<Type> Facts { get; } =
    [
        typeof(EveryDeclaredAudienceGranted),
        typeof(EveryDeclaredAudienceNoLongerGranted),
        typeof(ModuleDeclared),
        typeof(ModuleNoLongerDeclared),
        typeof(FeatureDeclared),
        typeof(FeatureNoLongerDeclared),
        typeof(SliceDeclared),
        typeof(SliceNoLongerDeclared),
        typeof(CommandDeclared),
        typeof(CommandNoLongerDeclared),
        typeof(QueryDeclared),
        typeof(QueryNoLongerDeclared),
        typeof(ScreenDeclared),
        typeof(ScreenNoLongerDeclared),
        typeof(AudienceDeclared),
        typeof(AudienceChanged),
        typeof(AudienceNoLongerDeclared),
        typeof(AvailabilityBlockDeclared),
        typeof(AvailabilityBlockChanged),
        typeof(AvailabilityBlockNoLongerDeclared),
        typeof(GateDeclared),
        typeof(GateChanged),
        typeof(GateNoLongerDeclared),
        typeof(ContextValueDeclared),
        typeof(ContextValueChanged),
        typeof(ContextValueNoLongerDeclared),
        typeof(PersonaDeclared),
        typeof(PersonaChanged),
        typeof(PersonaNoLongerDeclared),
        typeof(RehearsalDeclared),
        typeof(RehearsalPresetChanged),
        typeof(RehearsalAccessChanged),
        typeof(RehearsalNoLongerDeclared),
        typeof(SystemDeclared),
        typeof(SystemChanged),
        typeof(SystemNoLongerDeclared)
    ];

    /// <summary>
    /// Reads what was last reported for an environment. Facts of other environments, and anything that is not such a fact,
    /// are passed over.
    /// </summary>
    /// <param name="facts">The facts, oldest first.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>What was last reported.</returns>
    public static Declarations From(IEnumerable<object> facts, EnvironmentName environment)
    {
        var state = new Reported();
        foreach (var fact in facts)
        {
            state.Apply(fact, environment);
        }

        return state.ToDeclarations();
    }

    sealed class Reported
    {
        readonly Dictionary<string, DeclaredPart> _parts = new(StringComparer.Ordinal);
        readonly Dictionary<string, AudienceDeclared> _audiences = new(StringComparer.Ordinal);
        readonly Dictionary<string, AvailabilityBlockDeclared> _blocks = new(StringComparer.Ordinal);
        readonly Dictionary<string, GateDeclared> _gates = new(StringComparer.Ordinal);
        readonly Dictionary<string, ContextValueDeclared> _contextValues = new(StringComparer.Ordinal);
        readonly Dictionary<string, PersonaDeclared> _personas = new(StringComparer.Ordinal);
        readonly Dictionary<string, RehearsalDeclared> _rehearsals = new(StringComparer.Ordinal);
        readonly Dictionary<string, SystemDeclared> _systems = new(StringComparer.Ordinal);
        bool _everyDeclaredAudienceGranted;

        public Declarations ToDeclarations() =>
            new(_everyDeclaredAudienceGranted, _parts, _audiences, _blocks, _gates, _contextValues, _personas, _rehearsals, _systems);

        public void Apply(object fact, EnvironmentName environment)
        {
            switch (fact)
            {
                case EveryDeclaredAudienceGranted granted when granted.Environment == environment:
                    _everyDeclaredAudienceGranted = true;
                    break;
                case EveryDeclaredAudienceNoLongerGranted withdrawn when withdrawn.Environment == environment:
                    _everyDeclaredAudienceGranted = false;
                    break;

                case ModuleDeclared part when part.Environment == environment:
                    _parts[part.Path.Value] = new(DeclaredPartKind.Module, part.Path, part.Name);
                    break;
                case FeatureDeclared part when part.Environment == environment:
                    _parts[part.Path.Value] = new(DeclaredPartKind.Feature, part.Path, part.Name);
                    break;
                case SliceDeclared part when part.Environment == environment:
                    _parts[part.Path.Value] = new(DeclaredPartKind.Slice, part.Path, part.Name);
                    break;
                case CommandDeclared part when part.Environment == environment:
                    _parts[part.Path.Value] = new(DeclaredPartKind.Command, part.Path, part.Name);
                    break;
                case QueryDeclared part when part.Environment == environment:
                    _parts[part.Path.Value] = new(DeclaredPartKind.Query, part.Path, part.Name);
                    break;
                case ScreenDeclared part when part.Environment == environment:
                    _parts[part.Path.Value] = new(DeclaredPartKind.Screen, part.Path, part.Name);
                    break;
                case ModuleNoLongerDeclared part when part.Environment == environment:
                    RemovePart(part.Path.Value, DeclaredPartKind.Module);
                    break;
                case FeatureNoLongerDeclared part when part.Environment == environment:
                    RemovePart(part.Path.Value, DeclaredPartKind.Feature);
                    break;
                case SliceNoLongerDeclared part when part.Environment == environment:
                    RemovePart(part.Path.Value, DeclaredPartKind.Slice);
                    break;
                case CommandNoLongerDeclared part when part.Environment == environment:
                    RemovePart(part.Path.Value, DeclaredPartKind.Command);
                    break;
                case QueryNoLongerDeclared part when part.Environment == environment:
                    RemovePart(part.Path.Value, DeclaredPartKind.Query);
                    break;
                case ScreenNoLongerDeclared part when part.Environment == environment:
                    RemovePart(part.Path.Value, DeclaredPartKind.Screen);
                    break;

                case AudienceDeclared audience when audience.Environment == environment:
                    _audiences[audience.Name.Value] = audience;
                    break;
                case AudienceChanged audience when audience.Environment == environment:
                    _audiences[audience.Name.Value] = new(audience.Product, audience.Environment, audience.Name, audience.Description, audience.Source);
                    break;
                case AudienceNoLongerDeclared audience when audience.Environment == environment:
                    _audiences.Remove(audience.Name.Value);
                    break;

                case AvailabilityBlockDeclared block when block.Environment == environment:
                    _blocks[block.Name] = block;
                    break;
                case AvailabilityBlockChanged block when block.Environment == environment:
                    _blocks[block.Name] = new(block.Product, block.Environment, block.Name, block.Description, block.Source, block.Alternatives);
                    break;
                case AvailabilityBlockNoLongerDeclared block when block.Environment == environment:
                    _blocks.Remove(block.Name);
                    break;

                case GateDeclared gate when gate.Environment == environment:
                    _gates[gate.Target] = gate;
                    break;
                case GateChanged gate when gate.Environment == environment:
                    _gates[gate.Target] = new(gate.Product, gate.Environment, gate.Target, gate.Alternatives);
                    break;
                case GateNoLongerDeclared gate when gate.Environment == environment:
                    _gates.Remove(gate.Target);
                    break;

                case ContextValueDeclared value when value.Environment == environment:
                    _contextValues[Declarations.KeyOf(value.Scope, value.Name)] = value;
                    break;
                case ContextValueChanged value when value.Environment == environment:
                    _contextValues[Declarations.KeyOf(value.Scope, value.Name)] = new(value.Product, value.Environment, value.Scope, value.Name, value.Type, value.Origin, value.Required);
                    break;
                case ContextValueNoLongerDeclared value when value.Environment == environment:
                    _contextValues.Remove(Declarations.KeyOf(value.Scope, value.Name));
                    break;

                case PersonaDeclared persona when persona.Environment == environment:
                    _personas[persona.Name] = persona;
                    break;
                case PersonaChanged persona when persona.Environment == environment:
                    _personas[persona.Name] = new(persona.Product, persona.Environment, persona.Name, persona.Audiences);
                    break;
                case PersonaNoLongerDeclared persona when persona.Environment == environment:
                    _personas.Remove(persona.Name);
                    break;

                case RehearsalDeclared rehearsal when rehearsal.Environment == environment:
                    _rehearsals[rehearsal.Name.Key] = rehearsal;
                    break;
                case RehearsalPresetChanged preset when preset.Environment == environment && _rehearsals.TryGetValue(preset.Name.Key, out var declared):
                    _rehearsals[preset.Name.Key] = declared with { Name = preset.Name, Description = preset.Description, Grants = preset.Grants, Suspends = preset.Suspends };
                    break;
                case RehearsalAccessChanged access when access.Environment == environment && _rehearsals.TryGetValue(access.Name.Key, out var declared):
                    _rehearsals[access.Name.Key] = declared with { Availability = access.Availability, OverridesAvailability = access.OverridesAvailability };
                    break;
                case RehearsalNoLongerDeclared rehearsal when rehearsal.Environment == environment:
                    _rehearsals.Remove(rehearsal.Name.Key);
                    break;

                case SystemDeclared system when system.Environment == environment:
                    _systems[system.ClientId.Value] = system;
                    break;
                case SystemChanged system when system.Environment == environment:
                    _systems[system.ClientId.Value] = new(system.Product, system.Environment, system.ClientId, system.Kind, system.Name);
                    break;
                case SystemNoLongerDeclared system when system.Environment == environment:
                    _systems.Remove(system.ClientId.Value);
                    break;
            }
        }

        void RemovePart(string path, DeclaredPartKind kind)
        {
            if (_parts.TryGetValue(path, out var part) && part.Kind == kind)
            {
                _parts.Remove(path);
            }
        }
    }
}
