// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;

/// <summary>
/// What a product last reported and what it declares now, in Staging.
/// </summary>
public class declarations : Specification
{
    protected static readonly Product _product = "ledger";
    protected static readonly EnvironmentName _environment = "Staging";
    protected IReadOnlyList<object> _changes = [];

    /// <summary>
    /// Gets the changes between what was reported and what is declared now.
    /// </summary>
    /// <param name="reported">What was reported.</param>
    /// <param name="current">What is declared now.</param>
    /// <returns>The changes.</returns>
    protected static IReadOnlyList<object> Between(Declarations reported, Declarations current) =>
        DeclarationChanges.Between(_product, _environment, reported, current);

    /// <summary>
    /// Keys things by what identifies them.
    /// </summary>
    /// <typeparam name="T">The type of the things.</typeparam>
    /// <param name="key">What identifies each.</param>
    /// <param name="items">The things.</param>
    /// <returns>The things by key.</returns>
    protected static Dictionary<string, T> Keyed<T>(Func<T, string> key, params T[] items) =>
        items.ToDictionary(key, StringComparer.Ordinal);

    /// <summary>
    /// Describes a way to open something: holding every audience named.
    /// </summary>
    /// <param name="audiences">The audiences.</param>
    /// <returns>The alternative.</returns>
    protected static AvailabilityAlternative OpensFor(params string[] audiences) =>
        new([.. audiences.Select(audience => new AudienceName(audience))], []);

    /// <summary>
    /// Gets the types of the changes, in order.
    /// </summary>
    /// <returns>The types.</returns>
    protected IEnumerable<Type> Kinds() => _changes.Select(change => change.GetType());
}
#endif
