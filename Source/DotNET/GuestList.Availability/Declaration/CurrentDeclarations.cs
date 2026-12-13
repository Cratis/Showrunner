// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;
using Manifest = Cratis.Arc.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// Describes what a product declares now, as the facts it would report. Every collection is put in ordinal order, so
/// declaring the same things in another order declares the same.
/// </summary>
public static class CurrentDeclarations
{
    /// <summary>
    /// Describes what a product declares now.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="environment">The environment the product reports from.</param>
    /// <param name="manifest">What the model declares.</param>
    /// <param name="everyDeclaredAudienceGranted">Whether the environment grants every declared audience to everyone.</param>
    /// <param name="parts">The parts of the application.</param>
    /// <param name="systems">The systems that call the product. When a system is given more than once, the first one counts.</param>
    /// <param name="rehearsals">The rehearsals the application declares. When a rehearsal is given more than once, the last one counts.</param>
    /// <param name="access">
    /// Who the rehearsals are there for. Only what is given for a declared rehearsal counts, and when it is given more than
    /// once, the last one counts.
    /// </param>
    /// <returns>The declarations.</returns>
    public static Declarations From(
        Product product,
        EnvironmentName environment,
        Manifest.AvailabilityManifest manifest,
        bool everyDeclaredAudienceGranted,
        IEnumerable<DeclaredPart> parts,
        IEnumerable<SystemDeclaration> systems,
        IEnumerable<RehearsalDeclaration> rehearsals,
        IEnumerable<RehearsalAccessDeclaration> access)
    {
        var given = access
            .GroupBy(entry => entry.Rehearsal.Key, StringComparer.Ordinal)
            .ToDictionary(entries => entries.Key, entries => entries.Last(), StringComparer.Ordinal);

        return new(
            everyDeclaredAudienceGranted,
            Keyed(parts, part => part.Path.Value),
            Keyed(manifest.Audiences.Select(audience => new AudienceDeclared(product, environment, audience.Name.Value, audience.Description, audience.Source)), audience => audience.Name.Value),
            Keyed(manifest.Blocks.Select(block => new AvailabilityBlockDeclared(product, environment, block.Name, block.Description, block.Source, Alternatives(block.Alternatives))), block => block.Name),
            Keyed(manifest.Gates.Select(gate => new GateDeclared(product, environment, gate.Target, Alternatives(gate.Alternatives))), gate => gate.Target),
            Keyed(manifest.ContextValues.Select(value => new ContextValueDeclared(product, environment, string.Join('.', value.Scope.Path), value.Name, value.Type, value.Origin, value.Required)), value => Declarations.KeyOf(value.Scope, value.Name)),
            Keyed(manifest.Personas.Select(persona => new PersonaDeclared(product, environment, persona.Name, Names(persona.Audiences.Select(audience => audience.Value)))), persona => persona.Name),
            Keyed(rehearsals.Reverse().Select(rehearsal => Rehearsal(product, environment, rehearsal, given.GetValueOrDefault(rehearsal.Name.Key))), rehearsal => rehearsal.Name.Key),
            Keyed(systems.Select(system => new SystemDeclared(product, environment, system.ClientId, system.Kind, system.Name ?? string.Empty)), system => system.ClientId.Value));
    }

    /// <summary>
    /// Puts alternatives in ordinal order: the audiences and the conditions of each, and the alternatives themselves.
    /// </summary>
    /// <param name="alternatives">The alternatives.</param>
    /// <returns>The alternatives in order.</returns>
    public static IReadOnlyList<AvailabilityAlternative> Ordered(IEnumerable<AvailabilityAlternative> alternatives) =>
    [
        .. alternatives
            .Select(alternative => new AvailabilityAlternative(Names(alternative.Audiences.Select(audience => audience.Value)), [.. alternative.Conditions.Order(StringComparer.Ordinal)]))
            .OrderBy(Text, StringComparer.Ordinal)
    ];

    /// <summary>
    /// Describes alternatives as text, so two descriptions of the same alternatives read the same.
    /// </summary>
    /// <param name="alternatives">The alternatives.</param>
    /// <returns>The text.</returns>
    public static string Text(IEnumerable<AvailabilityAlternative> alternatives) =>
        string.Join('\u001e', alternatives.Select(Text).Order(StringComparer.Ordinal));

    static string Text(AvailabilityAlternative alternative) =>
        string.Join('\u001f', alternative.Audiences.Select(audience => audience.Value).Order(StringComparer.Ordinal)) + '\u001d' +
        string.Join('\u001f', alternative.Conditions.Order(StringComparer.Ordinal));

    static RehearsalDeclared Rehearsal(Product product, EnvironmentName environment, RehearsalDeclaration rehearsal, RehearsalAccessDeclaration? access) =>
        new(
            product,
            environment,
            rehearsal.Name,
            rehearsal.Description,
            Names(rehearsal.Grants.Select(audience => audience.Value)),
            Paths(rehearsal.Suspends),
            Ordered(access?.Availability ?? []),
            Ordered(access?.OverridesAvailability ?? []));

    static IReadOnlyList<AvailabilityAlternative> Alternatives(IEnumerable<Manifest.AvailabilityAlternative> alternatives) =>
        Ordered(alternatives.Select(alternative => new AvailabilityAlternative([.. alternative.Audiences.Select(audience => new AudienceName(audience.Value))], alternative.Conditions)));

    static IReadOnlyList<AudienceName> Names(IEnumerable<string> names) =>
        [.. names.Order(StringComparer.Ordinal).Select(name => new AudienceName(name))];

    static IReadOnlyList<PartPath> Paths(IEnumerable<PartPath> paths) =>
        [.. paths.Select(path => path.Value).Order(StringComparer.Ordinal).Select(path => new PartPath(path))];

    static Dictionary<string, T> Keyed<T>(IEnumerable<T> items, Func<T, string> key)
    {
        var keyed = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            keyed.TryAdd(key(item), item);
        }

        return keyed;
    }
}
