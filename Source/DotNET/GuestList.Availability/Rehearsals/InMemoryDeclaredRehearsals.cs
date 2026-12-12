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
    volatile IReadOnlyCollection<RehearsalDeclaration> _current = [];

    /// <inheritdoc/>
    public IReadOnlyCollection<RehearsalDeclaration> Current => _current;

    /// <summary>
    /// Replaces the rehearsals the application declares.
    /// </summary>
    /// <param name="rehearsals">The rehearsals.</param>
    public void Set(IEnumerable<RehearsalDeclaration> rehearsals) => _current = [.. rehearsals];
}
