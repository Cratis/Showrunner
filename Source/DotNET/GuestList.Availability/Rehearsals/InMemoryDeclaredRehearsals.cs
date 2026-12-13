// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Rehearsals;

/// <summary>
/// Represents an <see cref="IDeclaredRehearsals"/> that holds the rehearsals it was given. It holds none until it is given
/// some, which is how an application that declares no rehearsals reports.
/// </summary>
public class InMemoryDeclaredRehearsals : IDeclaredRehearsals
{
    volatile Declared _declared = new([], []);

    /// <inheritdoc/>
    public IReadOnlyCollection<RehearsalDeclaration> Current => _declared.Rehearsals;

    /// <inheritdoc/>
    public IReadOnlyCollection<RehearsalAccessDeclaration> Access => _declared.Access;

    /// <summary>
    /// Replaces the rehearsals the application declares. None of them says who it is there for.
    /// </summary>
    /// <param name="rehearsals">The rehearsals.</param>
    public void Set(IEnumerable<RehearsalDeclaration> rehearsals) => Set(rehearsals, []);

    /// <summary>
    /// Replaces the rehearsals the application declares, and who they are there for.
    /// </summary>
    /// <param name="rehearsals">The rehearsals.</param>
    /// <param name="access">Who the rehearsals are there for; a rehearsal that is not listed declares no availability.</param>
    public void Set(IEnumerable<RehearsalDeclaration> rehearsals, IEnumerable<RehearsalAccessDeclaration> access) =>
        _declared = new([.. rehearsals], [.. access]);

    sealed record Declared(IReadOnlyCollection<RehearsalDeclaration> Rehearsals, IReadOnlyCollection<RehearsalAccessDeclaration> Access);
}
