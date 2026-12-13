// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// Compares what a product declares now with what it last reported, and gives the facts that tell the difference, one per
/// change. Each thing is compared on its own: one that is new is declared, one that is declared differently is changed, and
/// one that is gone is no longer declared. A part never changes: one that is declared differently is no longer declared as it
/// was, and declared as it is.
/// </summary>
public static class DeclarationChanges
{
    /// <summary>
    /// Gets the facts that tell what changed. Within each kind of thing, what is no longer declared comes first, then the
    /// rest in the ordinal order of what identifies them.
    /// </summary>
    /// <param name="product">The product that reports.</param>
    /// <param name="environment">The environment it reports from.</param>
    /// <param name="reported">What it last reported.</param>
    /// <param name="current">What it declares now.</param>
    /// <returns>The facts, in the order to report them; none when nothing changed.</returns>
    public static IReadOnlyList<object> Between(Product product, EnvironmentName environment, Declarations reported, Declarations current)
    {
        var changes = new List<object>();
        if (current.EveryDeclaredAudienceGranted != reported.EveryDeclaredAudienceGranted)
        {
            changes.Add(current.EveryDeclaredAudienceGranted
                ? new EveryDeclaredAudienceGranted(product, environment)
                : new EveryDeclaredAudienceNoLongerGranted(product, environment));
        }

        changes.AddRange(Compare(
            reported.Parts,
            current.Parts,
            part => PartDeclared(product, environment, part),
            (before, now) => before.Kind == now.Kind && before.Name == now.Name ? [] : [PartNoLongerDeclared(product, environment, before), PartDeclared(product, environment, now)],
            part => PartNoLongerDeclared(product, environment, part)));

        changes.AddRange(Compare(
            reported.Audiences,
            current.Audiences,
            audience => audience with { Product = product, Environment = environment },
            (before, now) => before.Description == now.Description && before.Source == now.Source ? [] : [new AudienceChanged(product, environment, now.Name, now.Description, now.Source)],
            audience => new AudienceNoLongerDeclared(product, environment, audience.Name)));

        changes.AddRange(Compare(
            reported.ContextValues,
            current.ContextValues,
            value => value with { Product = product, Environment = environment },
            (before, now) => before.Type == now.Type && before.Origin == now.Origin && before.Required == now.Required ? [] : [new ContextValueChanged(product, environment, now.Scope, now.Name, now.Type, now.Origin, now.Required)],
            value => new ContextValueNoLongerDeclared(product, environment, value.Scope, value.Name)));

        changes.AddRange(Compare(
            reported.Blocks,
            current.Blocks,
            block => block with { Product = product, Environment = environment },
            (before, now) => before.Description == now.Description && before.Source == now.Source && SameAlternatives(before.Alternatives, now.Alternatives) ? [] : [new AvailabilityBlockChanged(product, environment, now.Name, now.Description, now.Source, now.Alternatives)],
            block => new AvailabilityBlockNoLongerDeclared(product, environment, block.Name)));

        changes.AddRange(Compare(
            reported.Gates,
            current.Gates,
            gate => gate with { Product = product, Environment = environment },
            (before, now) => SameAlternatives(before.Alternatives, now.Alternatives) ? [] : [new GateChanged(product, environment, now.Target, now.Alternatives)],
            gate => new GateNoLongerDeclared(product, environment, gate.Target)));

        changes.AddRange(Compare(
            reported.Personas,
            current.Personas,
            persona => persona with { Product = product, Environment = environment },
            (before, now) => SameNames(before.Audiences.Select(audience => audience.Value), now.Audiences.Select(audience => audience.Value)) ? [] : [new PersonaChanged(product, environment, now.Name, now.Audiences)],
            persona => new PersonaNoLongerDeclared(product, environment, persona.Name)));

        changes.AddRange(Compare(
            reported.Rehearsals,
            current.Rehearsals,
            rehearsal => rehearsal with { Product = product, Environment = environment },
            (before, now) => RehearsalChanges(product, environment, before, now),
            rehearsal => new RehearsalNoLongerDeclared(product, environment, rehearsal.Name)));

        changes.AddRange(Compare(
            reported.Systems,
            current.Systems,
            system => system with { Product = product, Environment = environment },
            (before, now) => before.Kind == now.Kind && before.Name == now.Name ? [] : [new SystemChanged(product, environment, now.ClientId, now.Kind, now.Name)],
            system => new SystemNoLongerDeclared(product, environment, system.ClientId)));

        return changes;
    }

    static IEnumerable<object> Compare<T>(
        IReadOnlyDictionary<string, T> reported,
        IReadOnlyDictionary<string, T> current,
        Func<T, object> declared,
        Func<T, T, IEnumerable<object>> changed,
        Func<T, object> removed)
    {
        foreach (var key in reported.Keys.Where(key => !current.ContainsKey(key)).Order(StringComparer.Ordinal))
        {
            yield return removed(reported[key]);
        }

        foreach (var key in current.Keys.Order(StringComparer.Ordinal))
        {
            foreach (var fact in reported.TryGetValue(key, out var before) ? changed(before, current[key]) : [declared(current[key])])
            {
                yield return fact;
            }
        }
    }

    static IEnumerable<object> RehearsalChanges(Product product, EnvironmentName environment, RehearsalDeclared before, RehearsalDeclared now)
    {
        if (before.Name.Value != now.Name.Value || before.Description != now.Description || !SameNames(before.Grants.Select(audience => audience.Value), now.Grants.Select(audience => audience.Value)) || !SameNames(before.Suspends.Select(part => part.Value), now.Suspends.Select(part => part.Value)))
        {
            yield return new RehearsalPresetChanged(product, environment, now.Name, now.Description, now.Grants, now.Suspends);
        }

        if (!SameAlternatives(before.Availability, now.Availability) || !SameAlternatives(before.OverridesAvailability, now.OverridesAvailability))
        {
            yield return new RehearsalAccessChanged(product, environment, now.Name, now.Availability, now.OverridesAvailability);
        }
    }

    static object PartDeclared(Product product, EnvironmentName environment, DeclaredPart part) => part.Kind switch
    {
        DeclaredPartKind.Module => new ModuleDeclared(product, environment, part.Path, part.Name),
        DeclaredPartKind.Feature => new FeatureDeclared(product, environment, part.Path, part.Name),
        DeclaredPartKind.Slice => new SliceDeclared(product, environment, part.Path, part.Name),
        DeclaredPartKind.Command => new CommandDeclared(product, environment, part.Path, part.Name),
        DeclaredPartKind.Query => new QueryDeclared(product, environment, part.Path, part.Name),
        _ => new ScreenDeclared(product, environment, part.Path, part.Name)
    };

    static object PartNoLongerDeclared(Product product, EnvironmentName environment, DeclaredPart part) => part.Kind switch
    {
        DeclaredPartKind.Module => new ModuleNoLongerDeclared(product, environment, part.Path),
        DeclaredPartKind.Feature => new FeatureNoLongerDeclared(product, environment, part.Path),
        DeclaredPartKind.Slice => new SliceNoLongerDeclared(product, environment, part.Path),
        DeclaredPartKind.Command => new CommandNoLongerDeclared(product, environment, part.Path),
        DeclaredPartKind.Query => new QueryNoLongerDeclared(product, environment, part.Path),
        _ => new ScreenNoLongerDeclared(product, environment, part.Path)
    };

    static bool SameAlternatives(IEnumerable<AvailabilityAlternative> first, IEnumerable<AvailabilityAlternative> second) =>
        string.Equals(CurrentDeclarations.Text(first), CurrentDeclarations.Text(second), StringComparison.Ordinal);

    static bool SameNames(IEnumerable<string> first, IEnumerable<string> second) =>
        first.Order(StringComparer.Ordinal).SequenceEqual(second.Order(StringComparer.Ordinal), StringComparer.Ordinal);
}
