// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Availability.Suspensions;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// Tells what kind every part of the application is, from the parts the availability engine discovered and the parts the
/// manifest lists.
/// </summary>
public static class ApplicationParts
{
    /// <summary>
    /// Gets every part of the application. A discovered part is a command when it is a model-bound command, and a query
    /// otherwise.
    /// </summary>
    /// <param name="listed">The parts the manifest lists.</param>
    /// <param name="discovered">The parts the engine discovered from the types; none when not given.</param>
    /// <returns>The parts, in the order of their paths.</returns>
    public static IReadOnlyList<DeclaredPart> From(IEnumerable<PartEntry> listed, DiscoveredParts? discovered = null)
    {
        var kinds = new Dictionary<string, DeclaredPartKind>(StringComparer.Ordinal);
        foreach (var type in discovered?.All ?? [])
        {
            kinds.TryAdd(PartPaths.For(type), type.IsDefined(typeof(CommandAttribute), false) ? DeclaredPartKind.Command : DeclaredPartKind.Query);
        }

        return From(listed, discovered?.Entries() ?? [], kinds);
    }

    /// <summary>
    /// Gets every part of the application. A part is taken as the kind it names. One that is named only a part is taken as
    /// the kind it was discovered as, and left out when it was not discovered, because its kind cannot be told. A path that is
    /// not valid is left out, and a path given twice is taken as it is discovered, or else as it is first listed.
    /// </summary>
    /// <param name="listed">The parts the manifest lists.</param>
    /// <param name="discovered">The parts discovered from the types.</param>
    /// <param name="kinds">The kind of each part discovered from the types, by path.</param>
    /// <returns>The parts, in the order of their paths.</returns>
    public static IReadOnlyList<DeclaredPart> From(IEnumerable<PartEntry> listed, IEnumerable<PartEntry> discovered, IReadOnlyDictionary<string, DeclaredPartKind> kinds)
    {
        var parts = new Dictionary<string, DeclaredPart>(StringComparer.Ordinal);
        foreach (var entry in discovered.Concat(listed))
        {
            if (!PartPath.IsValidPath(entry.Path) || parts.ContainsKey(entry.Path) || KindOf(entry, kinds) is not { } kind)
            {
                continue;
            }

            parts[entry.Path] = new DeclaredPart(kind, new PartPath(entry.Path), entry.Name ?? string.Empty);
        }

        return [.. parts.Values.OrderBy(part => part.Path.Value, StringComparer.Ordinal)];
    }

    static DeclaredPartKind? KindOf(PartEntry entry, IReadOnlyDictionary<string, DeclaredPartKind> kinds)
    {
        if (string.Equals(entry.Kind, PartEntry.PartKind, StringComparison.OrdinalIgnoreCase))
        {
            return kinds.TryGetValue(entry.Path, out var kind) ? kind : null;
        }

        if (string.Equals(entry.Kind, "ReadModel", StringComparison.OrdinalIgnoreCase))
        {
            return DeclaredPartKind.Query;
        }

        return Enum.GetValues<DeclaredPartKind>().Select(kind => (DeclaredPartKind?)kind).FirstOrDefault(kind => string.Equals(kind.ToString(), entry.Kind, StringComparison.OrdinalIgnoreCase));
    }
}
